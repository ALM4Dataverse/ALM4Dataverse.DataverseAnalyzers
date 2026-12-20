using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DataverseWebApiInPluginAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DataverseWebApiInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeStringLiteral, SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var creation = (ObjectCreationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(creation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var type = context.SemanticModel.GetTypeInfo(creation, context.CancellationToken).Type;
        if (type is null)
        {
            return;
        }

        string? display = null;
        if (AnalyzerHelpers.IsType(type, AnalyzerHelpers.ServiceClientType) ||
            AnalyzerHelpers.IsType(type, AnalyzerHelpers.CrmServiceClientType) ||
            AnalyzerHelpers.IsType(type, AnalyzerHelpers.OrganizationServiceProxyType))
        {
            display = type.Name;
        }

        if (display is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DataverseWebApiInPlugin,
                creation.GetLocation(),
                display));
        }
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (literal.Token.Value is not string text ||
            text.IndexOf("/api/data/", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(literal, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.DataverseWebApiInPlugin,
            literal.GetLocation(),
            "Dataverse Web API URL"));
    }
}
