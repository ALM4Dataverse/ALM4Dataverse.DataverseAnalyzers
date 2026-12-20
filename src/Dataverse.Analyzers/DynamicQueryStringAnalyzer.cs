using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DynamicQueryStringAnalyzer : DiagnosticAnalyzer
{
    private static readonly Regex FetchXmlMarkers = new(
        @"(?:<fetch[\s>]|</fetch\s*>|\?fetchxml=|<entity[\s>]|<attribute[\s>]|<condition[\s>]|<filter[\s>]|<link-entity[\s>])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ODataMarkers = new(
        @"(?:\$filter\b|\$orderby\b|\$select\b|\$expand\b|\$apply\b|\$top\b|/_api/|/api/data/)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> FetchXmlSanitizerNames = new(StringComparer.Ordinal)
    {
        "EscapeFetchXml",
        "EscapeFetchXmlValue",
        "EscapeXml",
        "EncodeXml",
    };

    private static readonly HashSet<string> ODataSanitizerNames = new(StringComparer.Ordinal)
    {
        "EscapeOData",
        "EscapeODataString",
        "EscapeODataValue",
        "EncodeOData",
        "EscapeDataString",
        "UrlEncode",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DynamicQueryString);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInterpolatedString, SyntaxKind.InterpolatedStringExpression);
        context.RegisterSyntaxNodeAction(AnalyzeBinaryExpression, SyntaxKind.AddExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInterpolatedString(SyntaxNodeAnalysisContext context)
    {
        var interpolated = (InterpolatedStringExpressionSyntax)context.Node;
        if (interpolated.Contents.Count == 0)
        {
            return;
        }

        var segments = new List<QuerySegment>();
        foreach (var content in interpolated.Contents)
        {
            if (content is InterpolatedStringTextSyntax text)
            {
                segments.Add(QuerySegment.Static(text.TextToken.ValueText));
            }
            else if (content is InterpolationSyntax interpolation)
            {
                segments.Add(QuerySegment.Dynamic(interpolation.Expression));
            }
        }

        if (segments.Any(segment => segment.Expression is not null))
        {
            AnalyzeSegments(context, segments, interpolated.GetLocation());
        }
    }

    private static void AnalyzeBinaryExpression(SyntaxNodeAnalysisContext context)
    {
        var binary = (BinaryExpressionSyntax)context.Node;
        if (binary.Parent is BinaryExpressionSyntax parent &&
            parent.IsKind(SyntaxKind.AddExpression) &&
            parent.OperatorToken.IsKind(SyntaxKind.PlusToken))
        {
            return;
        }

        var segments = new List<QuerySegment>();
        CollectBinaryParts(binary, context.SemanticModel, context.CancellationToken, segments);
        if (segments.Any(segment => segment.Expression is not null))
        {
            AnalyzeSegments(context, segments, binary.GetLocation());
        }
    }

    private static void CollectBinaryParts(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        List<QuerySegment> segments)
    {
        if (expression is BinaryExpressionSyntax binary &&
            binary.IsKind(SyntaxKind.AddExpression) &&
            binary.OperatorToken.IsKind(SyntaxKind.PlusToken))
        {
            CollectBinaryParts(binary.Left, semanticModel, cancellationToken, segments);
            CollectBinaryParts(binary.Right, semanticModel, cancellationToken, segments);
            return;
        }

        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        if (constant.HasValue)
        {
            segments.Add(QuerySegment.Static(constant.Value?.ToString() ?? string.Empty));
            return;
        }

        segments.Add(QuerySegment.Dynamic(expression));
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
        if (method is null ||
            method.Name != "Format" ||
            method.ContainingType?.SpecialType != SpecialType.System_String ||
            invocation.ArgumentList.Arguments.Count < 2)
        {
            return;
        }

        var formatArgument = invocation.ArgumentList.Arguments[0].Expression;
        var formatConstant = context.SemanticModel.GetConstantValue(formatArgument, context.CancellationToken);
        if (!formatConstant.HasValue || formatConstant.Value is not string format)
        {
            return;
        }

        var markerIndex = FindMarkerIndex(format, out var isFetchXml);
        if (markerIndex < 0)
        {
            return;
        }

        foreach (var argument in invocation.ArgumentList.Arguments.Skip(1))
        {
            if (!IsSafeValue(argument.Expression, context.SemanticModel, context.CancellationToken, isFetchXml))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.DynamicQueryString,
                    invocation.GetLocation(),
                    isFetchXml ? "FetchXML" : "OData"));
                return;
            }
        }
    }

    private static void AnalyzeSegments(
        SyntaxNodeAnalysisContext context,
        IReadOnlyList<QuerySegment> segments,
        Location location)
    {
        var staticText = string.Concat(segments.Where(segment => segment.Text is not null).Select(segment => segment.Text));
        var markerIndex = FindMarkerIndex(staticText, out var isFetchXml);
        if (markerIndex < 0)
        {
            return;
        }

        var staticCount = 0;
        foreach (var segment in segments)
        {
            if (segment.Text is not null)
            {
                staticCount += segment.Text.Length;
                continue;
            }

            if (segment.Expression is null)
            {
                continue;
            }

            // Dynamic values before the first query marker are URL/prefix pieces,
            // not values embedded into the query syntax itself.
            if (staticCount <= markerIndex)
            {
                continue;
            }

            if (!IsSafeValue(segment.Expression, context.SemanticModel, context.CancellationToken, isFetchXml))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.DynamicQueryString,
                    location,
                    isFetchXml ? "FetchXML" : "OData"));
                return;
            }
        }
    }

    private static int FindMarkerIndex(string text, out bool isFetchXml)
    {
        var fetchMatch = FetchXmlMarkers.Match(text);
        if (fetchMatch.Success)
        {
            isFetchXml = true;
            return fetchMatch.Index;
        }

        var odataMatch = ODataMarkers.Match(text);
        isFetchXml = false;
        return odataMatch.Success ? odataMatch.Index : -1;
    }

    private static bool IsSafeValue(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        bool isFetchXml)
    {
        var current = expression;
        while (current is ParenthesizedExpressionSyntax parenthesized)
        {
            current = parenthesized.Expression;
        }

        var constant = semanticModel.GetConstantValue(current, cancellationToken);
        if (constant.HasValue)
        {
            return true;
        }

        var type = semanticModel.GetTypeInfo(current, cancellationToken).Type;
        if (type is not null &&
            (type.SpecialType == SpecialType.System_Boolean ||
             type.SpecialType == SpecialType.System_Char ||
             type.SpecialType == SpecialType.System_SByte ||
             type.SpecialType == SpecialType.System_Byte ||
             type.SpecialType == SpecialType.System_Int16 ||
             type.SpecialType == SpecialType.System_UInt16 ||
             type.SpecialType == SpecialType.System_Int32 ||
             type.SpecialType == SpecialType.System_UInt32 ||
             type.SpecialType == SpecialType.System_Int64 ||
             type.SpecialType == SpecialType.System_UInt64 ||
             type.SpecialType == SpecialType.System_Single ||
             type.SpecialType == SpecialType.System_Double ||
             type.SpecialType == SpecialType.System_Decimal ||
             type.ToDisplayString() == "System.Guid" ||
             type.TypeKind == TypeKind.Enum))
        {
            return true;
        }

        if (current is CastExpressionSyntax cast)
        {
            return IsSafeValue(cast.Expression, semanticModel, cancellationToken, isFetchXml);
        }

        if (current is ConditionalExpressionSyntax conditional)
        {
            return IsSafeValue(conditional.WhenTrue, semanticModel, cancellationToken, isFetchXml) &&
                   IsSafeValue(conditional.WhenFalse, semanticModel, cancellationToken, isFetchXml);
        }

        if (current is BinaryExpressionSyntax binary &&
            binary.IsKind(SyntaxKind.CoalesceExpression))
        {
            return IsSafeValue(binary.Left, semanticModel, cancellationToken, isFetchXml) &&
                   IsSafeValue(binary.Right, semanticModel, cancellationToken, isFetchXml);
        }

        if (current is InvocationExpressionSyntax invocation)
        {
            var method = AnalyzerHelpers.GetMethodSymbol(invocation, semanticModel, cancellationToken);
            if (method is null)
            {
                return false;
            }

            var containingType = method.ContainingType?.ToDisplayString();
            if (isFetchXml)
            {
                if (FetchXmlSanitizerNames.Contains(method.Name) ||
                    (method.Name == "Escape" && containingType == "System.Security.SecurityElement"))
                {
                    return true;
                }
            }
            else if (ODataSanitizerNames.Contains(method.Name) ||
                     (method.Name == "EscapeDataString" && containingType == "System.Uri") ||
                     (method.Name == "UrlEncode" && (containingType == "System.Web.HttpUtility" || containingType == "System.Net.WebUtility")))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class QuerySegment
    {
        private QuerySegment(string? text, ExpressionSyntax? expression)
        {
            Text = text;
            Expression = expression;
        }

        public string? Text { get; }

        public ExpressionSyntax? Expression { get; }

        public static QuerySegment Static(string text) => new QuerySegment(text, null);

        public static QuerySegment Dynamic(ExpressionSyntax expression) => new QuerySegment(null, expression);
    }
}
