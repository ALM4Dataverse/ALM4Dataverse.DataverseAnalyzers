using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ColumnSetAllColumnsAnalyzer : DiagnosticAnalyzer
{
    private const string ColumnSetType = "Microsoft.Xrm.Sdk.Query.ColumnSet";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.ColumnSetAllColumns);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeStringLiteral, SyntaxKind.StringLiteralExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInterpolatedText, SyntaxKind.InterpolatedStringText);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        var type = context.SemanticModel.GetTypeInfo(objectCreation, context.CancellationToken).Type;
        if (!AnalyzerHelpers.IsType(type, ColumnSetType))
        {
            return;
        }

        if (objectCreation.ArgumentList?.Arguments.Count == 1 &&
            AnalyzerHelpers.IsTrueLiteral(objectCreation.ArgumentList.Arguments[0].Expression))
        {
            Report(context, objectCreation.GetLocation(), "ColumnSet(true)");
            return;
        }

        if (objectCreation.Initializer is null)
        {
            return;
        }

        foreach (var expression in objectCreation.Initializer.Expressions)
        {
            if (expression is AssignmentExpressionSyntax assignment &&
                assignment.Left is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == "AllColumns" &&
                AnalyzerHelpers.IsTrueLiteral(assignment.Right))
            {
                Report(context, assignment.GetLocation(), "AllColumns = true");
            }
        }
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsTrueLiteral(assignment.Right) ||
            assignment.Left is not MemberAccessExpressionSyntax memberAccess ||
            memberAccess.Name.Identifier.ValueText != "AllColumns")
        {
            return;
        }

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, context.CancellationToken).Type;
        if (AnalyzerHelpers.IsType(receiverType, ColumnSetType))
        {
            Report(context, assignment.GetLocation(), "AllColumns = true");
        }
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (literal.Token.ValueText.IndexOf("<all-attributes", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Report(context, literal.GetLocation(), "FetchXML <all-attributes/>");
        }
    }

    private static void AnalyzeInterpolatedText(SyntaxNodeAnalysisContext context)
    {
        var text = (InterpolatedStringTextSyntax)context.Node;
        if (text.TextToken.ValueText.IndexOf("<all-attributes", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Report(context, text.GetLocation(), "FetchXML <all-attributes/>");
        }
    }

    private static void Report(SyntaxNodeAnalysisContext context, Location location, string pattern)
    {
        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ColumnSetAllColumns, location, pattern));
    }
}
