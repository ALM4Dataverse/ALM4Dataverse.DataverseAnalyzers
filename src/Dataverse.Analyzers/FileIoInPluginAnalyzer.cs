using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileIoInPluginAnalyzer : DiagnosticAnalyzer
{
    private static readonly string[] BlockedTypeNames =
    {
        "File",
        "Directory",
        "FileInfo",
        "DirectoryInfo",
        "FileStream",
        "StreamReader",
        "StreamWriter",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.FileIoInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(objectCreation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var type = context.SemanticModel.GetTypeInfo(objectCreation, context.CancellationToken).Type;
        if (AnalyzerHelpers.IsTypeInNamespace(type, "System.IO", BlockedTypeNames))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.FileIoInPlugin, objectCreation.GetLocation(), type!.ToDisplayString()));
        }
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(invocation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var method = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol;
        var containingType = method?.ContainingType;
        if (AnalyzerHelpers.IsTypeInNamespace(containingType, "System.IO", BlockedTypeNames))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.FileIoInPlugin,
                invocation.GetLocation(),
                $"{containingType!.Name}.{method!.Name}"));
        }
    }
}
