using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginSelfUpdateAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginSelfUpdate);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (invocation.ArgumentList.Arguments.Count == 0 ||
            !AnalyzerHelpers.IsInsidePluginOrWorkflow(invocation, context.SemanticModel, context.CancellationToken) ||
            !AnalyzerHelpers.IsOrganizationServiceInvocation(invocation, context.SemanticModel, context.CancellationToken, "Update"))
        {
            return;
        }

        var argument = invocation.ArgumentList.Arguments[0].Expression;
        if (IsTriggeringRecord(argument, invocation, context.SemanticModel, context.CancellationToken, new HashSet<ISymbol>(SymbolEqualityComparer.Default), 0))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.PluginSelfUpdate,
                invocation.GetLocation()));
        }
    }

    private static bool IsTriggeringRecord(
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
            return IsTriggeringRecord(cast.Expression, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is BinaryExpressionSyntax binary && binary.IsKind(SyntaxKind.AsExpression))
        {
            return IsTriggeringRecord(binary.Left, usage, semanticModel, cancellationToken, visited, depth + 1);
        }

        if (expression is ElementAccessExpressionSyntax elementAccess)
        {
            return ReferencesContextTarget(expression) || IsContextPrimaryEntityExpression(elementAccess);
        }

        if (expression is InvocationExpressionSyntax invocation)
        {
            return ReferencesContextTarget(invocation) || IsContextPrimaryEntityExpression(invocation);
        }

        if (expression is ObjectCreationExpressionSyntax creation)
        {
            return IsContextPrimaryEntityExpression(creation);
        }

        if (expression is IdentifierNameSyntax identifier)
        {
            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (symbol is null || !visited.Add(symbol))
            {
                return false;
            }

            if (symbol is ILocalSymbol)
            {
                foreach (var reference in symbol.DeclaringSyntaxReferences)
                {
                    var declaration = reference.GetSyntax(cancellationToken);
                    if (declaration is VariableDeclaratorSyntax { Initializer: not null } declarator &&
                        IsTriggeringRecord(declarator.Initializer.Value, usage, semanticModel, cancellationToken, visited, depth + 1))
                    {
                        return true;
                    }

                    if (declaration is SingleVariableDesignationSyntax designation &&
                        IsPatternFromContextTarget(designation, semanticModel, cancellationToken))
                    {
                        return true;
                    }
                }

                var member = usage.FirstAncestorOrSelf<MemberDeclarationSyntax>();
                if (member is not null)
                {
                    foreach (var assignment in member.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                    {
                        if (assignment.SpanStart >= usage.SpanStart)
                        {
                            continue;
                        }

                        var leftSymbol = semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol;
                        if (SymbolEqualityComparer.Default.Equals(leftSymbol, symbol) &&
                            IsTriggeringRecord(assignment.Right, usage, semanticModel, cancellationToken, visited, depth + 1))
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private static bool ReferencesContextTarget(SyntaxNode node)
    {
        var text = node.ToString();
        if (text.IndexOf("PrimaryEntityId", System.StringComparison.Ordinal) >= 0)
        {
            return true;
        }

        return text.IndexOf("InputParameters", System.StringComparison.Ordinal) >= 0 &&
               (text.IndexOf("\"Target\"", System.StringComparison.Ordinal) >= 0 ||
                text.IndexOf("'Target'", System.StringComparison.Ordinal) >= 0);
    }

    private static bool IsContextPrimaryEntityExpression(SyntaxNode node)
    {
        return node.ToString().IndexOf("PrimaryEntityId", System.StringComparison.Ordinal) >= 0;
    }

    private static bool IsPatternFromContextTarget(
        SingleVariableDesignationSyntax designation,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var ancestor = designation.Parent;
        while (ancestor is not null)
        {
            if (ancestor is IsPatternExpressionSyntax pattern)
            {
                if (ReferencesContextTarget(pattern.Expression))
                {
                    return true;
                }

                var statement = pattern.FirstAncestorOrSelf<StatementSyntax>();
                return statement is not null && ReferencesContextTarget(statement);
            }

            if (ancestor is StatementSyntax statementNode)
            {
                return ReferencesContextTarget(statementNode);
            }

            ancestor = ancestor.Parent;
        }

        return false;
    }
}
