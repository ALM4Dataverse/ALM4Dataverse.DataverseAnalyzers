using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PagingConsistencyAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.InconsistentPaging);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(
            AnalyzeStringLiteral,
            SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var creation = (ObjectCreationExpressionSyntax)context.Node;
        var type = context.SemanticModel.GetTypeInfo(creation, context.CancellationToken).Type;
        if (!AnalyzerHelpers.IsType(type, "Microsoft.Xrm.Sdk.Query.QueryExpression"))
        {
            return;
        }

        var querySymbol = GetQuerySymbol(creation, context.SemanticModel, context.CancellationToken);
        var containingMember = creation.FirstAncestorOrSelf<MemberDeclarationSyntax>();

        var distinct = InitializerHasTrueAssignment(creation.Initializer, "Distinct", context.SemanticModel, context.CancellationToken);
        var topCount = InitializerHasNonZeroAssignment(creation.Initializer, "TopCount", context.SemanticModel, context.CancellationToken);
        var pageInfo = InitializerHasNonNullAssignment(creation.Initializer, "PageInfo", context.SemanticModel, context.CancellationToken);
        var returnTotal = InitializerSetsReturnTotalRecordCount(creation.Initializer, context.SemanticModel, context.CancellationToken);
        var hasOrders = creation.Initializer?.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Any(
            node => AnalyzerHelpers.IsType(
                context.SemanticModel.GetTypeInfo(node, context.CancellationToken).Type,
                "Microsoft.Xrm.Sdk.Query.OrderExpression")) == true;

        if (querySymbol is not null && containingMember is not null)
        {
            foreach (var assignment in containingMember.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (!IsQueryPropertyAssignment(assignment, querySymbol, context.SemanticModel, context.CancellationToken))
                {
                    continue;
                }

                var memberAccess = (MemberAccessExpressionSyntax)assignment.Left;
                switch (memberAccess.Name.Identifier.ValueText)
                {
                    case "Distinct":
                        if (IsTrue(assignment.Right, context.SemanticModel, context.CancellationToken))
                        {
                            distinct = true;
                        }

                        break;
                    case "TopCount":
                        if (!IsZero(assignment.Right, context.SemanticModel, context.CancellationToken))
                        {
                            topCount = true;
                        }

                        break;
                    case "PageInfo":
                        if (!AnalyzerHelpers.IsNullExpression(assignment.Right, context.SemanticModel, context.CancellationToken))
                        {
                            pageInfo = true;
                            returnTotal |= ExpressionSetsReturnTotalRecordCount(
                                assignment.Right,
                                context.SemanticModel,
                                context.CancellationToken,
                                0);
                        }

                        break;
                    case "ReturnTotalRecordCount":
                        if (IsTrue(assignment.Right, context.SemanticModel, context.CancellationToken) &&
                            assignment.Left.ToString().IndexOf("PageInfo", StringComparison.Ordinal) >= 0)
                        {
                            returnTotal = true;
                        }

                        break;
                }
            }

            foreach (var invocation in containingMember.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (IsOrderAddition(invocation, querySymbol, context.SemanticModel, context.CancellationToken))
                {
                    hasOrders = true;
                    break;
                }
            }
        }

        if (distinct && !hasOrders)
        {
            Report(context, creation.GetLocation(), "Distinct is true but no OrderExpression is configured");
        }

        if (topCount && pageInfo)
        {
            Report(context, creation.GetLocation(), "TopCount is combined with paging via PageInfo");
        }

        if (topCount && returnTotal)
        {
            Report(context, creation.GetLocation(), "ReturnTotalRecordCount is requested together with TopCount");
        }
    }

    private static ISymbol? GetQuerySymbol(
        ObjectCreationExpressionSyntax creation,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (creation.Parent is EqualsValueClauseSyntax equalsValue &&
            equalsValue.Parent is VariableDeclaratorSyntax declarator)
        {
            return semanticModel.GetDeclaredSymbol(declarator, cancellationToken);
        }

        if (creation.Parent is AssignmentExpressionSyntax assignment &&
            assignment.Right == creation)
        {
            return semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol;
        }

        return null;
    }

    private static bool InitializerHasTrueAssignment(
        InitializerExpressionSyntax? initializer,
        string propertyName,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (initializer is null)
        {
            return false;
        }

        foreach (var assignment in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == propertyName &&
                IsTrue(assignment.Right, semanticModel, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool InitializerHasNonZeroAssignment(
        InitializerExpressionSyntax? initializer,
        string propertyName,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (initializer is null)
        {
            return false;
        }

        foreach (var assignment in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == propertyName &&
                !IsZero(assignment.Right, semanticModel, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool InitializerHasNonNullAssignment(
        InitializerExpressionSyntax? initializer,
        string propertyName,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (initializer is null)
        {
            return false;
        }

        foreach (var assignment in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == propertyName &&
                !AnalyzerHelpers.IsNullExpression(assignment.Right, semanticModel, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool InitializerSetsReturnTotalRecordCount(
        InitializerExpressionSyntax? initializer,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (initializer is null)
        {
            return false;
        }

        foreach (var assignment in initializer.Expressions.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == "PageInfo" &&
                ExpressionSetsReturnTotalRecordCount(assignment.Right, semanticModel, cancellationToken, 0))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ExpressionSetsReturnTotalRecordCount(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        int depth)
    {
        if (depth > 4)
        {
            return false;
        }

        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        if (expression is ObjectCreationExpressionSyntax creation)
        {
            return InitializerHasTrueAssignment(creation.Initializer, "ReturnTotalRecordCount", semanticModel, cancellationToken);
        }

        if (expression is IdentifierNameSyntax identifier)
        {
            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (symbol is not null)
            {
                foreach (var reference in symbol.DeclaringSyntaxReferences)
                {
                    if (reference.GetSyntax(cancellationToken) is VariableDeclaratorSyntax { Initializer: not null } declarator &&
                        ExpressionSetsReturnTotalRecordCount(declarator.Initializer.Value, semanticModel, cancellationToken, depth + 1))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsQueryPropertyAssignment(
        AssignmentExpressionSyntax assignment,
        ISymbol querySymbol,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        if (assignment.Left is not MemberAccessExpressionSyntax memberAccess)
        {
            return false;
        }

        var receiver = semanticModel.GetSymbolInfo(memberAccess.Expression, cancellationToken).Symbol;
        return SymbolEqualityComparer.Default.Equals(receiver, querySymbol);
    }

    private static bool IsOrderAddition(
        InvocationExpressionSyntax invocation,
        ISymbol querySymbol,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var method = AnalyzerHelpers.GetMethodSymbol(invocation, semanticModel, cancellationToken);
        if (method is null)
        {
            return false;
        }

        if (method.Name == "AddOrder" && invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            var receiver = semanticModel.GetSymbolInfo(memberAccess.Expression, cancellationToken).Symbol;
            return SymbolEqualityComparer.Default.Equals(receiver, querySymbol);
        }

        if (method.Name == "Add" &&
            invocation.Expression is MemberAccessExpressionSyntax addAccess &&
            addAccess.Expression is MemberAccessExpressionSyntax ordersAccess &&
            ordersAccess.Name.Identifier.ValueText == "Orders")
        {
            var receiver = semanticModel.GetSymbolInfo(ordersAccess.Expression, cancellationToken).Symbol;
            return SymbolEqualityComparer.Default.Equals(receiver, querySymbol);
        }

        return false;
    }

    private static bool IsTrue(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        return AnalyzerHelpers.IsBooleanTrue(expression, semanticModel, cancellationToken);
    }

    private static bool IsZero(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        return constant.HasValue &&
               (constant.Value is int intValue && intValue == 0 ||
                constant.Value is long longValue && longValue == 0);
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (literal.Token.Value is not string text ||
            text.IndexOf("<fetch", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(text);
        }
        catch (Exception)
        {
            return;
        }

        var fetch = document.Root;
        if (fetch is null || !string.Equals(fetch.Name.LocalName, "fetch", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var distinct = string.Equals(GetAttribute(fetch, "distinct"), "true", StringComparison.OrdinalIgnoreCase);
        var top = GetAttribute(fetch, "top");
        var page = GetAttribute(fetch, "page");
        var pagingCookie = GetAttribute(fetch, "paging-cookie");
        var returnTotal = string.Equals(GetAttribute(fetch, "returntotalrecordcount"), "true", StringComparison.OrdinalIgnoreCase);

        if (distinct && !fetch.Descendants().Any(element => string.Equals(element.Name.LocalName, "order", StringComparison.OrdinalIgnoreCase)))
        {
            Report(context, literal.GetLocation(), "FetchXML distinct is true but no order element is configured");
        }

        if (!string.IsNullOrEmpty(top) && (!string.IsNullOrEmpty(page) || !string.IsNullOrEmpty(pagingCookie)))
        {
            Report(context, literal.GetLocation(), "FetchXML top is combined with paging attributes");
        }

        if (!string.IsNullOrEmpty(top) && returnTotal)
        {
            Report(context, literal.GetLocation(), "FetchXML returntotalrecordcount is requested together with top");
        }
    }

    private static string? GetAttribute(XElement element, string name)
    {
        foreach (var attribute in element.Attributes())
        {
            if (string.Equals(attribute.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))
            {
                return attribute.Value;
            }
        }

        return null;
    }

    private static void Report(SyntaxNodeAnalysisContext context, Location location, string message)
    {
        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.InconsistentPaging, location, message));
    }
}
