using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NullableAttributeDereferenceAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.NullableAttributeDereference);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMemberAccess, SyntaxKind.SimpleMemberAccessExpression);
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        var memberAccess = (MemberAccessExpressionSyntax)context.Node;
        ExpressionSyntax expression = memberAccess.Expression;
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        if (expression is PostfixUnaryExpressionSyntax postfix &&
            postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression))
        {
            expression = postfix.Operand;
            while (expression is ParenthesizedExpressionSyntax parenthesized)
            {
                expression = parenthesized.Expression;
            }
        }

        if (expression is not InvocationExpressionSyntax invocation)
        {
            return;
        }

        var method = AnalyzerHelpers.GetMethodSymbol(invocation, context.SemanticModel, context.CancellationToken);
        if (method is null ||
            method.Name != "GetAttributeValue" ||
            method.ContainingType?.ToDisplayString() != "Microsoft.Xrm.Sdk.Entity" ||
            method.TypeArguments.Length != 1)
        {
            return;
        }

        var typeArgument = method.TypeArguments[0];
        if (typeArgument is IErrorTypeSymbol || !MayReturnNull(typeArgument))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.NullableAttributeDereference,
            memberAccess.GetLocation(),
            typeArgument.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            memberAccess.Name.Identifier.ValueText));
    }

    private static bool MayReturnNull(ITypeSymbol type)
    {
        if (type.IsReferenceType)
        {
            return true;
        }

        if (type is INamedTypeSymbol named &&
            named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return true;
        }

        return type is ITypeParameterSymbol typeParameter && typeParameter.HasReferenceTypeConstraint;
    }
}
