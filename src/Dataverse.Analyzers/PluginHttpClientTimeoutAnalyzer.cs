using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginHttpClientTimeoutAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginHttpClientTimeout);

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

        if (objectCreation.Initializer is not null)
        {
            foreach (var expression in objectCreation.Initializer.Expressions)
            {
                if (expression is AssignmentExpressionSyntax assignment &&
                    assignment.Left is IdentifierNameSyntax identifier &&
                    identifier.Identifier.ValueText == "Timeout")
                {
                    return;
                }
            }
        }

        if (!AnalyzerHelpers.TryGetVariableName(objectCreation, out var variableName))
        {
            variableName = "HttpClient";
        }
        else if (AnalyzerHelpers.HasMemberAssignmentInContainingMember(objectCreation, variableName, "Timeout"))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginHttpClientTimeout, objectCreation.GetLocation(), variableName));
    }
}
