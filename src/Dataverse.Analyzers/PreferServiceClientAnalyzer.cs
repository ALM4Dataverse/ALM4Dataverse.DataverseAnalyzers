using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PreferServiceClientAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PreferServiceClient);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeIdentifier, SyntaxKind.IdentifierName);
    }

    private static void AnalyzeIdentifier(SyntaxNodeAnalysisContext context)
    {
        var identifier = (IdentifierNameSyntax)context.Node;
        var name = identifier.Identifier.ValueText;
        if (name != "CrmServiceClient" && name != "OrganizationServiceProxy")
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol;
        var type = symbol as INamedTypeSymbol ??
                   (symbol as IMethodSymbol)?.ContainingType ??
                   context.SemanticModel.GetTypeInfo(identifier, context.CancellationToken).Type;
        var expectedType = name == "CrmServiceClient"
            ? AnalyzerHelpers.CrmServiceClientType
            : AnalyzerHelpers.OrganizationServiceProxyType;
        if (AnalyzerHelpers.IsType(type, expectedType))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PreferServiceClient, identifier.GetLocation(), name));
        }
    }
}
