using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConsoleOutputInPluginAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.ConsoleOutputInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(invocation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var method = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol;
        if (method?.ContainingType?.ToDisplayString() == "System.Console")
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ConsoleOutputInPlugin, invocation.GetLocation(), $"Console.{method.Name}"));
        }
    }
}
