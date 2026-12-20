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
    public const string InvalidPluginExecutionExceptionType = "Microsoft.Xrm.Sdk.InvalidPluginExecutionException";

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
