using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StatelessPluginAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginStateless);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            AnalyzeAssignment,
            SyntaxKind.SimpleAssignmentExpression,
            SyntaxKind.AddAssignmentExpression,
            SyntaxKind.SubtractAssignmentExpression,
            SyntaxKind.MultiplyAssignmentExpression,
            SyntaxKind.DivideAssignmentExpression,
            SyntaxKind.ModuloAssignmentExpression,
            SyntaxKind.AndAssignmentExpression,
            SyntaxKind.OrAssignmentExpression,
            SyntaxKind.ExclusiveOrAssignmentExpression,
            SyntaxKind.LeftShiftAssignmentExpression,
            SyntaxKind.RightShiftAssignmentExpression,
            SyntaxKind.UnsignedRightShiftAssignmentExpression,
            SyntaxKind.CoalesceAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeUnary, SyntaxKind.PreIncrementExpression, SyntaxKind.PostIncrementExpression, SyntaxKind.PreDecrementExpression, SyntaxKind.PostDecrementExpression);
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        AnalyzeTarget(context, assignment.Left);
    }

    private static void AnalyzeUnary(SyntaxNodeAnalysisContext context)
    {
        ExpressionSyntax? target = context.Node switch
        {
            PrefixUnaryExpressionSyntax prefix => prefix.Operand,
            PostfixUnaryExpressionSyntax postfix => postfix.Operand,
            _ => null,
        };

        if (target is not null)
        {
            AnalyzeTarget(context, target);
        }
    }

    private static void AnalyzeTarget(SyntaxNodeAnalysisContext context, ExpressionSyntax target)
    {
        var classDeclaration = target.FirstAncestorOrSelf<ClassDeclarationSyntax>();
        if (classDeclaration is null || target.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is not null)
        {
            return;
        }

        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration, context.CancellationToken) as INamedTypeSymbol;
        if (!AnalyzerHelpers.IsPluginClass(classSymbol))
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(target, context.CancellationToken).Symbol;
        if (symbol is not IFieldSymbol && symbol is not IPropertySymbol)
        {
            return;
        }

        if (symbol is IFieldSymbol { IsConst: true } || symbol is IFieldSymbol { IsReadOnly: true })
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(symbol.ContainingType, classSymbol))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginStateless, target.GetLocation(), symbol.Name));
    }
}
