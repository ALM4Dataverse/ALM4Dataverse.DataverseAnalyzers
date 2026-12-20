using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BatchRequestInPluginAnalyzer : DiagnosticAnalyzer
{
    private static readonly string[] BatchRequestTypes =
    {
        "ExecuteMultipleRequest",
        "ExecuteTransactionRequest",
        "CreateMultipleRequest",
        "UpdateMultipleRequest",
        "UpsertMultipleRequest",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.BatchRequestInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(objectCreation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var type = context.SemanticModel.GetTypeInfo(objectCreation, context.CancellationToken).Type;
        if (AnalyzerHelpers.IsTypeInNamespace(type, "Microsoft.Xrm.Sdk.Messages", BatchRequestTypes))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.BatchRequestInPlugin, objectCreation.GetLocation(), type!.Name));
        }
    }
}
