using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginTracingAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginUsesTracing);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeClass, SyntaxKind.ClassDeclaration);
    }

    private static void AnalyzeClass(SyntaxNodeAnalysisContext context)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(declaration, context.CancellationToken);
        if (!AnalyzerHelpers.IsPluginClass(classSymbol))
        {
            return;
        }

        var declaresExecute = classSymbol!.GetMembers("Execute")
            .OfType<IMethodSymbol>()
            .Any(method => method.Parameters.Length == 1 &&
                           AnalyzerHelpers.IsType(method.Parameters[0].Type, "System.IServiceProvider"));
        if (!declaresExecute)
        {
            return;
        }

        foreach (var invocation in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
            if (method is not null &&
                method.Name == "Trace" &&
                AnalyzerHelpers.IsType(method.ContainingType, AnalyzerHelpers.ITracingServiceType))
            {
                return;
            }
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.PluginUsesTracing,
            declaration.Identifier.GetLocation(),
            classSymbol.Name));
    }
}
