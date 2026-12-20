using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SwallowedPluginExceptionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.SwallowedPluginException);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeCatchClause, SyntaxKind.CatchClause);
    }

    private static void AnalyzeCatchClause(SyntaxNodeAnalysisContext context)
    {
        var catchClause = (CatchClauseSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(catchClause, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var hasThrow = false;
        foreach (var descendant in catchClause.Block.DescendantNodes(node =>
                     node is not AnonymousFunctionExpressionSyntax &&
                     node is not LocalFunctionStatementSyntax))
        {
            if (descendant is ThrowStatementSyntax || descendant is ThrowExpressionSyntax)
            {
                hasThrow = true;
                break;
            }
        }

        if (!hasThrow)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.SwallowedPluginException,
                catchClause.CatchKeyword.GetLocation()));
        }
    }
}
