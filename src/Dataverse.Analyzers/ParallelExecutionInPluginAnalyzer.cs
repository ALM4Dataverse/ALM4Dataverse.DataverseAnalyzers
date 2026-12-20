using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ParallelExecutionInPluginAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.ParallelExecutionInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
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
        if (containingType is null)
        {
            return;
        }

        var ns = containingType.ContainingNamespace?.ToDisplayString();
        var typeName = containingType.Name;
        var methodName = method!.Name;
        string? pattern = null;
        if ((ns == "System.Threading.Tasks" && typeName == "Task" && methodName == "Run") ||
            (ns == "System.Threading.Tasks" && typeName == "TaskFactory" && methodName == "StartNew"))
        {
            pattern = $"Task.{methodName}()";
        }
        else if (ns == "System.Threading.Tasks" && typeName == "Parallel" && methodName is "For" or "ForEach" or "Invoke")
        {
            pattern = $"Parallel.{methodName}()";
        }
        else if (ns == "System.Threading" && typeName == "ThreadPool" && methodName == "QueueUserWorkItem")
        {
            pattern = "ThreadPool.QueueUserWorkItem()";
        }

        if (pattern is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ParallelExecutionInPlugin, invocation.GetLocation(), pattern));
        }
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(objectCreation, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var type = context.SemanticModel.GetTypeInfo(objectCreation, context.CancellationToken).Type;
        string? pattern = null;
        if (AnalyzerHelpers.IsTypeInNamespace(type, "System.Threading", "Thread"))
        {
            pattern = "new Thread()";
        }
        else if (AnalyzerHelpers.IsTypeInNamespace(type, "System.Threading.Tasks", "Task", "Task`1"))
        {
            pattern = "new Task()";
        }

        if (pattern is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ParallelExecutionInPlugin, objectCreation.GetLocation(), pattern));
        }
    }
}
