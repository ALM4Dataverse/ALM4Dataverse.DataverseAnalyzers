using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UpdateRetrievedEntityAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.UpdateRetrievedEntity);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsOrganizationServiceInvocation(invocation, context.SemanticModel, context.CancellationToken, "Update"))
        {
            return;
        }

        var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
        if (method is null || invocation.ArgumentList.Arguments.Count == 0)
        {
            return;
        }

        var argument = invocation.ArgumentList.Arguments[0].Expression;
        if (ComesFromRetrieve(
                argument,
                invocation,
                context.SemanticModel,
                context.CancellationToken,
                new HashSet<ISymbol>(SymbolEqualityComparer.Default),
                0))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.UpdateRetrievedEntity, invocation.GetLocation()));
        }
    }

    private static bool ComesFromRetrieve(
        ExpressionSyntax expression,
        SyntaxNode usage,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        HashSet<ISymbol> visited,
        int depth)
    {
        if (depth > 6)
        {
            return false;
        }

        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        if (expression is CastExpressionSyntax cast)
        {
            return ComesFromRetrieve(cast.Expression, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is PostfixUnaryExpressionSyntax postfix &&
            (postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression) ||
             postfix.IsKind(SyntaxKind.PostIncrementExpression) ||
             postfix.IsKind(SyntaxKind.PostDecrementExpression)))
        {
            return ComesFromRetrieve(postfix.Operand, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is PrefixUnaryExpressionSyntax prefix &&
            prefix.IsKind(SyntaxKind.LogicalNotExpression))
        {
            return false;
        }

        if (expression is InvocationExpressionSyntax invocation)
        {
            var method = AnalyzerHelpers.GetMethodSymbol(invocation, semanticModel, cancellationToken);
            if (method is not null &&
                AnalyzerHelpers.IsOrganizationServiceType(method.ContainingType) &&
                (method.Name == "Retrieve" || method.Name == "RetrieveMultiple"))
            {
                return true;
            }

            if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                if (memberAccess.Expression is IdentifierNameSyntax methodReceiverIdentifier)
                {
                    var receiverSymbol = semanticModel.GetSymbolInfo(methodReceiverIdentifier, cancellationToken).Symbol;
                    if (receiverSymbol is IMethodSymbol callMethod &&
                        AnalyzerHelpers.IsOrganizationServiceType(callMethod.ContainingType) &&
                        (callMethod.Name == "Retrieve" || callMethod.Name == "RetrieveMultiple"))
                    {
                        return true;
                    }
                }

                return ComesFromRetrieve(
                    memberAccess.Expression,
                    usage,
                    semanticModel,
                    cancellationToken,
                    visited,
                    depth + 1);
            }

            return false;
        }

        if (expression is ElementAccessExpressionSyntax elementAccess)
        {
            return ComesFromRetrieve(elementAccess.Expression, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is MemberAccessExpressionSyntax member)
        {
            if (member.Name.Identifier.ValueText == "Entities")
            {
                return ComesFromRetrieve(member.Expression, usage, semanticModel, cancellationToken, visited, depth + 1);
            }

            return ComesFromRetrieve(member.Expression, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is IdentifierNameSyntax identifier)
        {
            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (symbol is null || !visited.Add(symbol))
            {
                return false;
            }

            foreach (var initializer in GetInitializers(symbol, usage, semanticModel, cancellationToken))
            {
                if (ComesFromRetrieve(initializer, usage, semanticModel, cancellationToken, visited, depth + 1))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static IEnumerable<ExpressionSyntax> GetInitializers(
        ISymbol symbol,
        SyntaxNode usage,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        foreach (var reference in symbol.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax(cancellationToken);
            if (syntax is VariableDeclaratorSyntax declarator && declarator.Initializer is not null)
            {
                yield return declarator.Initializer.Value;
            }
            else if (syntax is ParameterSyntax)
            {
                continue;
            }
        }

        var member = usage.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (member is null)
        {
            yield break;
        }

        foreach (var assignment in member.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.SpanStart >= usage.SpanStart)
            {
                continue;
            }

            var leftSymbol = semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol;
            if (SymbolEqualityComparer.Default.Equals(leftSymbol, symbol))
            {
                yield return assignment.Right;
            }
        }
    }
}
