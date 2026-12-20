using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginHttpClientKeepAliveAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginHttpClientKeepAlive);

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
        if (type?.ToDisplayString() != "System.Net.Http.HttpClient")
        {
            return;
        }

        var member = objectCreation.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (member is not null &&
            member.DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .Any(memberAccess => memberAccess.Name.Identifier.ValueText == "ConnectionClose"))
        {
            return;
        }

        if (!AnalyzerHelpers.TryGetVariableName(objectCreation, out var variableName))
        {
            variableName = "HttpClient";
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginHttpClientKeepAlive, objectCreation.GetLocation(), variableName));
    }
}
