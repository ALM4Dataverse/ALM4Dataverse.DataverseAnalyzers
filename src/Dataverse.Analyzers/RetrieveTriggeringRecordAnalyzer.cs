using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RetrieveTriggeringRecordAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.RetrieveTriggeringRecord);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.ArgumentList.Arguments.Count < 2 ||
            !AnalyzerHelpers.IsInsidePluginOrWorkflow(invocation, context.SemanticModel, context.CancellationToken) ||
            !AnalyzerHelpers.IsOrganizationServiceInvocation(invocation, context.SemanticModel, context.CancellationToken, "Retrieve"))
        {
            return;
        }

        var entityArgument = invocation.ArgumentList.Arguments[0].Expression;
        var idArgument = invocation.ArgumentList.Arguments[1].Expression;
        if (idArgument.ToString().IndexOf("PrimaryEntityId", StringComparison.Ordinal) < 0)
        {
            return;
        }

        var referencesPrimaryEntityName = entityArgument.ToString().IndexOf("PrimaryEntityName", StringComparison.Ordinal) >= 0;
        if (!referencesPrimaryEntityName && !MatchesRegisteredEntity(invocation, entityArgument, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.RetrieveTriggeringRecord,
            invocation.GetLocation()));
    }

    private static bool MatchesRegisteredEntity(
        SyntaxNode node,
        ExpressionSyntax entityArgument,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var entityName = AnalyzerHelpers.GetConstantString(entityArgument, semanticModel, cancellationToken);
        if (entityName is null || string.IsNullOrWhiteSpace(entityName))
        {
            return false;
        }

        var classDeclaration = node.FirstAncestorOrSelf<ClassDeclarationSyntax>();
        if (classDeclaration is null)
        {
            return false;
        }

        foreach (var attribute in classDeclaration.AttributeLists.SelectMany(list => list.Attributes))
        {
            if (!AnalyzerHelpers.IsCrmPluginRegistrationAttribute(attribute))
            {
                continue;
            }

            var entityBinding = AnalyzerHelpers.FindAttributeArgument(attribute, 1, "entity", semanticModel, cancellationToken);
            if (entityBinding is null)
            {
                continue;
            }

            var registered = AnalyzerHelpers.GetConstantString(entityBinding.Syntax.Expression, semanticModel, cancellationToken);
            if (string.Equals(registered?.Trim(), entityName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
