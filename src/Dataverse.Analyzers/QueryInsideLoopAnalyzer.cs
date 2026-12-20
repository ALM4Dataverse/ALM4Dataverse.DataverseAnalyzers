using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class QueryInsideLoopAnalyzer : DiagnosticAnalyzer
{
    private static readonly string[] QueryMethods = { "Retrieve", "RetrieveMultiple", "Execute" };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.QueryInsideLoop);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, Microsoft.CodeAnalysis.CSharp.SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsOrganizationServiceInvocation(
                invocation,
                context.SemanticModel,
                context.CancellationToken,
                QueryMethods))
        {
            return;
        }

        if (!AnalyzerHelpers.IsInsideLoop(invocation) && !AnalyzerHelpers.IsInsideIterationLambda(invocation))
        {
            return;
        }

        var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
        if (method is null)
        {
            return;
        }

        if ((method.Name == "RetrieveMultiple" || method.Name == "Execute") &&
            AnalyzerHelpers.IsLoopPaginationRelated(invocation))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.QueryInsideLoop,
            invocation.GetLocation(),
            $"IOrganizationService.{method.Name}"));
    }
}
