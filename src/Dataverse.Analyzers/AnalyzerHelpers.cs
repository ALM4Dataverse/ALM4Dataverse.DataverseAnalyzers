using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

internal static class AnalyzerHelpers
{
    public const string IPluginType = "Microsoft.Xrm.Sdk.IPlugin";
    public const string ServiceClientType = "Microsoft.PowerPlatform.Dataverse.Client.ServiceClient";
    public const string CrmServiceClientType = "Microsoft.Xrm.Tooling.Connector.CrmServiceClient";
    public const string OrganizationServiceProxyType = "Microsoft.Xrm.Sdk.Client.OrganizationServiceProxy";
    public const string IOrganizationServiceType = "Microsoft.Xrm.Sdk.IOrganizationService";
    public const string IOrganizationServiceFactoryType = "Microsoft.Xrm.Sdk.IOrganizationServiceFactory";
    public const string IPluginExecutionContextType = "Microsoft.Xrm.Sdk.IPluginExecutionContext";
    public const string ITracingServiceType = "Microsoft.Xrm.Sdk.ITracingService";
    public const string InvalidPluginExecutionExceptionType = "Microsoft.Xrm.Sdk.InvalidPluginExecutionException";
    public const string EntityType = "Microsoft.Xrm.Sdk.Entity";
    public const string EntityReferenceType = "Microsoft.Xrm.Sdk.EntityReference";
    public const string AppDomainType = "System.AppDomain";

    private static readonly string[] WorkflowBaseTypes =
    {
        "System.Activities.Activity",
        "System.Activities.CodeActivity",
        "System.Activities.NativeActivity",
    };

    public static bool IsType(ITypeSymbol? type, string fullName)
    {
        if (type is null)
        {
            return false;
        }

        if (type.ToDisplayString() == fullName)
        {
            return true;
        }

        return type is INamedTypeSymbol named && named.OriginalDefinition.ToDisplayString() == fullName;
    }

    public static bool IsTypeInNamespace(ITypeSymbol? type, string namespaceName, params string[] names)
    {
        if (type is null || type.ContainingNamespace?.ToDisplayString() != namespaceName)
        {
            return false;
        }

        var simpleName = type.Name;
        var tick = simpleName.IndexOf('`');
        if (tick >= 0)
        {
            simpleName = simpleName.Substring(0, tick);
        }

        return names.Contains(simpleName, StringComparer.Ordinal);
    }

    public static bool IsPluginClass(INamedTypeSymbol? classSymbol)
    {
        return classSymbol is not null &&
               classSymbol.AllInterfaces.Any(interfaceSymbol => interfaceSymbol.ToDisplayString() == IPluginType);
    }

    public static bool ImplementsInterface(ITypeSymbol? type, string fullName)
    {
        if (type is null)
        {
            return false;
        }

        if (type.ToDisplayString() == fullName)
        {
            return true;
        }

        return type.AllInterfaces.Any(interfaceSymbol => interfaceSymbol.ToDisplayString() == fullName);
    }

    public static bool IsOrganizationServiceType(ITypeSymbol? type)
    {
        return ImplementsInterface(type, IOrganizationServiceType);
    }

    public static bool IsBooleanTrue(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        return constant.HasValue && constant.Value is bool value && value;
    }

    public static bool IsNullExpression(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        ExpressionSyntax current = expression;
        while (current is ParenthesizedExpressionSyntax parenthesized)
        {
            current = parenthesized.Expression;
        }

        if (current is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return true;
        }

        if (current is DefaultExpressionSyntax)
        {
            return true;
        }

        if (current is CastExpressionSyntax cast)
        {
            return IsNullExpression(cast.Expression, semanticModel, cancellationToken);
        }

        var constant = semanticModel.GetConstantValue(current, cancellationToken);
        return constant.HasValue && constant.Value is null;
    }

    public static IMethodSymbol? GetMethodSymbol(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        return semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol as IMethodSymbol;
    }

    public static bool IsOrganizationServiceInvocation(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        params string[] methodNames)
    {
        var method = GetMethodSymbol(invocation, semanticModel, cancellationToken);
        if (method is null || !methodNames.Contains(method.Name, StringComparer.Ordinal))
        {
            return false;
        }

        var receiverType = method.ContainingType;
        if (method.IsStatic)
        {
            return false;
        }

        return IsOrganizationServiceType(receiverType);
    }

    public static bool IsInsideLoop(SyntaxNode node)
    {
        return node.Ancestors().Any(ancestor =>
            ancestor is ForStatementSyntax ||
            ancestor is ForEachStatementSyntax ||
            ancestor is ForEachVariableStatementSyntax ||
            ancestor is WhileStatementSyntax ||
            ancestor is DoStatementSyntax);
    }

    public static bool IsLoopPaginationRelated(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is not (ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax or WhileStatementSyntax or DoStatementSyntax))
            {
                continue;
            }

            foreach (var token in ancestor.DescendantTokens())
            {
                if (token.IsKind(SyntaxKind.IdentifierToken))
                {
                    switch (token.ValueText)
                    {
                        case "PageInfo":
                        case "PagingCookie":
                        case "PageNumber":
                        case "nextLink":
                        case "fetchXmlPagingCookie":
                            return true;
                    }
                }
            }

            return false;
        }

        return false;
    }

    private static readonly HashSet<string> IterationMethods = new HashSet<string>(StringComparer.Ordinal)
    {
        "ForEach",
        "Select",
        "SelectMany",
        "Where",
        "Any",
        "All",
        "Count",
        "LongCount",
        "First",
        "FirstOrDefault",
        "Single",
        "SingleOrDefault",
        "Last",
        "LastOrDefault",
        "Sum",
        "Average",
        "Min",
        "Max",
        "Aggregate",
        "GroupBy",
        "OrderBy",
        "OrderByDescending",
        "ThenBy",
        "ThenByDescending",
        "Exists",
        "Find",
        "FindAll",
        "RemoveAll",
        "TrueForAll",
    };

    public static bool IsInsideIterationLambda(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is AnonymousFunctionExpressionSyntax)
            {
                var current = ancestor.Parent;
                while (current is ParenthesizedExpressionSyntax or ArgumentSyntax)
                {
                    current = current.Parent;
                }

                if (current is ArgumentListSyntax argumentList &&
                    argumentList.Parent is InvocationExpressionSyntax invocation)
                {
                    var name = GetInvokedMethodName(invocation);
                    if (name is not null && IterationMethods.Contains(name))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (ancestor is MemberDeclarationSyntax)
            {
                return false;
            }
        }

        return false;
    }

    private static string? GetInvokedMethodName(InvocationExpressionSyntax invocation)
    {
        switch (invocation.Expression)
        {
            case IdentifierNameSyntax identifier:
                return identifier.Identifier.ValueText;
            case MemberAccessExpressionSyntax memberAccess:
                return memberAccess.Name.Identifier.ValueText;
            case MemberBindingExpressionSyntax memberBinding:
                return memberBinding.Name.Identifier.ValueText;
            default:
                return null;
        }
    }

    public static bool IsInTestFile(SyntaxTree syntaxTree)
    {
        var path = syntaxTree.FilePath;
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        var normalized = path.Replace('\\', '/');
        return normalized.IndexOf("/tests/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               normalized.IndexOf("/test/", StringComparison.OrdinalIgnoreCase) >= 0 ||
               normalized.IndexOf(".tests.cs", StringComparison.OrdinalIgnoreCase) >= 0 ||
               normalized.IndexOf("tests.cs", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static string? TryGetAnalyzerConfigValue(SyntaxNodeAnalysisContext context, string key)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Node.SyntaxTree);
        return options.TryGetValue(key, out var value) ? value : null;
    }

    public static string? TryGetAnalyzerConfigValue(OperationAnalysisContext context, string key)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Operation.Syntax.SyntaxTree);
        return options.TryGetValue(key, out var value) ? value : null;
    }

    public static bool IsWorkflowClass(INamedTypeSymbol? classSymbol)
    {
        var current = classSymbol?.BaseType;
        while (current is not null)
        {
            if (WorkflowBaseTypes.Contains(current.ToDisplayString(), StringComparer.Ordinal))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    public static bool IsPluginOrWorkflowClass(INamedTypeSymbol? classSymbol)
    {
        return IsPluginClass(classSymbol) || IsWorkflowClass(classSymbol);
    }

    public static bool IsInsidePluginOrWorkflow(SyntaxNode node, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var typeDeclaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (typeDeclaration is null)
        {
            return false;
        }

        return IsPluginOrWorkflowClass(semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken) as INamedTypeSymbol);
    }

    public static bool IsInsidePlugin(SyntaxNode node, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var typeDeclaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (typeDeclaration is null)
        {
            return false;
        }

        return IsPluginClass(semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken) as INamedTypeSymbol);
    }

    public static string? GetConstantString(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        return constant.HasValue ? constant.Value as string : null;
    }

    public static string GetInvocationDisplay(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol as IMethodSymbol;
        if (symbol is null)
        {
            return invocation.Expression.ToString();
        }

        return $"{symbol.ContainingType?.Name}.{symbol.Name}";
    }

    public static bool IsTrueLiteral(ExpressionSyntax expression)
    {
        return expression is LiteralExpressionSyntax literal &&
               literal.IsKind(SyntaxKind.TrueLiteralExpression);
    }

    public static AttributeArgumentBinding? FindAttributeArgument(AttributeSyntax attribute, int position, string name, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var positional = new List<AttributeArgumentSyntax>();
        foreach (var argument in attribute.ArgumentList?.Arguments ?? default)
        {
            if (argument.NameEquals is not null)
            {
                if (string.Equals(argument.NameEquals.Name.Identifier.ValueText, name, StringComparison.OrdinalIgnoreCase))
                {
                    return new AttributeArgumentBinding(argument);
                }

                continue;
            }

            if (argument.NameColon is not null)
            {
                if (string.Equals(argument.NameColon.Name.Identifier.ValueText, name, StringComparison.OrdinalIgnoreCase))
                {
                    return new AttributeArgumentBinding(argument);
                }

                continue;
            }

            positional.Add(argument);
        }

        if (position >= 0 && position < positional.Count)
        {
            return new AttributeArgumentBinding(positional[position]);
        }

        return null;
    }

    public static bool IsCrmPluginRegistrationAttribute(AttributeSyntax attribute)
    {
        return attribute.Name.ToString().IndexOf("CrmPluginRegistration", StringComparison.Ordinal) >= 0;
    }

    public static bool TryGetVariableName(ObjectCreationExpressionSyntax objectCreation, out string variableName)
    {
        variableName = string.Empty;
        if (objectCreation.Parent is EqualsValueClauseSyntax equalsValue &&
            equalsValue.Parent is VariableDeclaratorSyntax declarator)
        {
            variableName = declarator.Identifier.ValueText;
            return true;
        }

        if (objectCreation.Parent is AssignmentExpressionSyntax assignment &&
            assignment.Right == objectCreation &&
            assignment.Left is IdentifierNameSyntax identifier)
        {
            variableName = identifier.Identifier.ValueText;
            return true;
        }

        return false;
    }

    public static bool IsInUsingScope(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is UsingStatementSyntax)
            {
                return true;
            }

            if (ancestor is LocalDeclarationStatementSyntax localDeclaration && localDeclaration.UsingKeyword != default)
            {
                return true;
            }

            if (ancestor is MemberDeclarationSyntax)
            {
                return false;
            }
        }

        return false;
    }

    public static bool IsDirectlyReturned(SyntaxNode node)
    {
        SyntaxNode? current = node;
        while (current?.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax)
        {
            current = current.Parent;
        }

        return current?.Parent is ReturnStatementSyntax or ArrowExpressionClauseSyntax or ThrowExpressionSyntax;
    }

    public static bool HasMemberAssignmentInContainingMember(SyntaxNode node, string variableName, string memberName)
    {
        var current = node;
        while (current is not null)
        {
            foreach (var assignment in current.DescendantNodes().OfType<AssignmentExpressionSyntax>())
            {
                if (IsVariableMember(assignment.Left, variableName, memberName))
                {
                    return true;
                }
            }

            if (current is MemberDeclarationSyntax)
            {
                break;
            }

            current = current.Parent;
        }

        return false;
    }

    public static bool HasMemberAccessInContainingMember(SyntaxNode node, string variableName, string memberName)
    {
        var current = node;
        while (current is not null)
        {
            foreach (var memberAccess in current.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
            {
                if (memberAccess.Name.Identifier.ValueText == memberName &&
                    memberAccess.Expression is IdentifierNameSyntax identifier &&
                    identifier.Identifier.ValueText == variableName)
                {
                    return true;
                }
            }

            if (current is MemberDeclarationSyntax)
            {
                break;
            }

            current = current.Parent;
        }

        return false;
    }

    public static bool IsVariableMember(ExpressionSyntax expression, string variableName, string memberName)
    {
        if (expression is MemberAccessExpressionSyntax memberAccess)
        {
            return memberAccess.Name.Identifier.ValueText == memberName &&
                   memberAccess.Expression is IdentifierNameSyntax identifier &&
                   identifier.Identifier.ValueText == variableName;
        }

        return false;
    }
}

internal sealed class AttributeArgumentBinding
{
    public AttributeArgumentBinding(AttributeArgumentSyntax syntax)
    {
        Syntax = syntax;
    }

    public AttributeArgumentSyntax Syntax { get; }
}
