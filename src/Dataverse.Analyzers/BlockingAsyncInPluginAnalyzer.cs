using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlockingAsyncInPluginAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.BlockingAsyncInPlugin);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var memberAccess = (MemberAccessExpressionSyntax)context.Node;
        if (memberAccess.Name.Identifier.ValueText != "Result" ||
            !AnalyzerHelpers.IsInsidePluginOrWorkflow(memberAccess, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var receiverType = context.SemanticModel.GetTypeInfo(memberAccess.Expression, context.CancellationToken).Type;
        if (IsAwaitableType(receiverType))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.BlockingAsyncInPlugin, memberAccess.GetLocation(), "Task.Result"));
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
        if (containingType is null)
        {
            return;
        }

        var namespaceName = containingType.ContainingNamespace?.ToDisplayString();
        if (method!.Name == "Wait" && IsAwaitableType(containingType))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.BlockingAsyncInPlugin, invocation.GetLocation(), "Task.Wait()"));
        }
        else if (method.Name == "GetResult" &&
                 namespaceName == "System.Runtime.CompilerServices" &&
                 containingType.Name.Contains("Awaiter", StringComparison.Ordinal))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.BlockingAsyncInPlugin, invocation.GetLocation(), "GetAwaiter().GetResult()"));
        }
    }

    private static bool IsAwaitableType(ITypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        if (type.ContainingNamespace?.ToDisplayString() != "System.Threading.Tasks")
        {
            return false;
        }

        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0)
        {
            name = name.Substring(0, tick);
        }

        return name == "Task" || name == "ValueTask";
    }
}
