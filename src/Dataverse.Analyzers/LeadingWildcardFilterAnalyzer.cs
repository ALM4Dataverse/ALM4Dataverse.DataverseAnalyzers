using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LeadingWildcardFilterAnalyzer : DiagnosticAnalyzer
{
    private static readonly Regex ConditionTagPattern = new(
        @"<condition\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AttributePattern = new(
        @"([A-Za-z][A-Za-z0-9-]*)\s*=\s*(['""])(.*?)\2",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ODataFunctionPattern = new(
        @"\b(startswith|endswith|contains|substringof)\s*\(\s*[^,()]+,\s*'(?<value>[^']*)'",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.LeadingWildcardFilter);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(
            AnalyzeStringLiteral,
            SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var creation = (ObjectCreationExpressionSyntax)context.Node;
        var type = context.SemanticModel.GetTypeInfo(creation, context.CancellationToken).Type;
        if (!AnalyzerHelpers.IsType(type, "Microsoft.Xrm.Sdk.Query.ConditionExpression") ||
            creation.ArgumentList is null ||
            creation.ArgumentList.Arguments.Count < 2)
        {
            return;
        }

        AnalyzeCondition(
            context,
            creation.ArgumentList.Arguments[1].Expression,
            creation.ArgumentList.Arguments.Count > 2 ? creation.ArgumentList.Arguments[2].Expression : null,
            creation.GetLocation());
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
        if (method is null ||
            method.Name != "AddCondition" ||
            method.ContainingType?.ToDisplayString() != "Microsoft.Xrm.Sdk.Query.FilterExpression" ||
            invocation.ArgumentList is null)
        {
            return;
        }

        ExpressionSyntax? operatorExpression = null;
        ExpressionSyntax? valueExpression = null;
        var argumentIndex = 0;
        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            var parameterName = argument.NameColon?.Name.Identifier.ValueText;
            IParameterSymbol? parameter = null;
            if (parameterName is not null)
            {
                parameter = method.Parameters.Length > 0 && method.Parameters[0].Name == parameterName
                    ? method.Parameters[0]
                    : FindParameter(method, parameterName);
            }
            else if (argumentIndex < method.Parameters.Length)
            {
                parameter = method.Parameters[argumentIndex];
            }

            if (parameter is not null)
            {
                if (parameter.Name == "conditionOperator")
                {
                    operatorExpression = argument.Expression;
                }
                else if (parameter.Name == "value")
                {
                    valueExpression = argument.Expression;
                }
            }

            argumentIndex++;
        }

        if (operatorExpression is not null)
        {
            AnalyzeCondition(context, operatorExpression, valueExpression, invocation.GetLocation());
        }
    }

    private static IParameterSymbol? FindParameter(IMethodSymbol method, string name)
    {
        foreach (var parameter in method.Parameters)
        {
            if (parameter.Name == name)
            {
                return parameter;
            }
        }

        return null;
    }

    private static void AnalyzeCondition(
        SyntaxNodeAnalysisContext context,
        ExpressionSyntax operatorExpression,
        ExpressionSyntax? valueExpression,
        Location location)
    {
        var operatorName = GetConditionOperatorName(operatorExpression, context.SemanticModel, context.CancellationToken);
        if (operatorName is null)
        {
            return;
        }

        if (operatorName.IndexOf("EndsWith", StringComparison.OrdinalIgnoreCase) >= 0 ||
            operatorName.IndexOf("EndWith", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (valueExpression is not null &&
                TryGetConstantOrPrefix(valueExpression, context.SemanticModel, context.CancellationToken, out var suffixValue) &&
                suffixValue.Length > 0)
            {
                Report(context, location, $"{operatorName}('{valueExpression}')");
            }

            return;
        }

        if (!string.Equals(operatorName, "Like", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(operatorName, "NotLike", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (valueExpression is not null &&
            TryGetConstantOrPrefix(valueExpression, context.SemanticModel, context.CancellationToken, out var value) &&
            IsLeadingWildcard(value))
        {
            Report(context, location, $"{operatorName} '{value}'");
        }
    }

    private static string? GetConditionOperatorName(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var current = expression;
        while (current is ParenthesizedExpressionSyntax parenthesized)
        {
            current = parenthesized.Expression;
        }

        if (current is CastExpressionSyntax cast)
        {
            current = cast.Expression;
        }

        var symbol = semanticModel.GetSymbolInfo(current, cancellationToken).Symbol as IFieldSymbol;
        if (symbol?.ContainingType?.ToDisplayString() == "Microsoft.Xrm.Sdk.Query.ConditionOperator")
        {
            return symbol.Name;
        }

        return null;
    }

    private static bool TryGetConstantOrPrefix(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        out string value)
    {
        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        if (constant.HasValue && constant.Value is string constantString)
        {
            value = constantString;
            return true;
        }

        if (expression is InterpolatedStringExpressionSyntax interpolated &&
            interpolated.Contents.Count > 0 &&
            interpolated.Contents[0] is InterpolatedStringTextSyntax text)
        {
            value = text.TextToken.ValueText;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool IsLeadingWildcard(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        var candidate = value;
        if (candidate[0] == '-' || candidate[0] == '\'')
        {
            candidate = candidate.Substring(1);
        }

        if (candidate.Length == 0)
        {
            return false;
        }

        if (candidate[0] == '%' || candidate[0] == '_')
        {
            return true;
        }

        return candidate.Length >= 2 &&
               candidate[0] == '[' &&
               (candidate[1] == '^' || candidate[1] == '!');
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (literal.Token.Value is not string text || text.Length == 0)
        {
            return;
        }

        if (text.IndexOf("<condition", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            foreach (Match conditionMatch in ConditionTagPattern.Matches(text))
            {
                var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (Match attributeMatch in AttributePattern.Matches(conditionMatch.Value))
                {
                    attributes[attributeMatch.Groups[1].Value] = attributeMatch.Groups[3].Value;
                }

                if (!attributes.TryGetValue("operator", out var op) ||
                    !attributes.TryGetValue("value", out var value))
                {
                    continue;
                }

                if (string.Equals(op, "ends-with", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(op, "not-end-with", StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Length > 0)
                    {
                        Report(context, literal.GetLocation(), $"{op} '{value}'");
                    }
                }
                else if ((string.Equals(op, "like", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(op, "not-like", StringComparison.OrdinalIgnoreCase)) &&
                         IsLeadingWildcard(value))
                {
                    Report(context, literal.GetLocation(), $"{op} '{value}'");
                }
            }
        }

        foreach (Match match in ODataFunctionPattern.Matches(text))
        {
            var function = match.Groups[1].Value;
            var value = match.Groups["value"].Value;
            if ((string.Equals(function, "endswith", StringComparison.OrdinalIgnoreCase) && value.Length > 0) ||
                IsLeadingWildcard(value))
            {
                Report(context, literal.GetLocation(), $"{function}('{value}')");
            }
        }
    }

    private static void Report(SyntaxNodeAnalysisContext context, Location location, string pattern)
    {
        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.LeadingWildcardFilter, location, pattern));
    }
}
