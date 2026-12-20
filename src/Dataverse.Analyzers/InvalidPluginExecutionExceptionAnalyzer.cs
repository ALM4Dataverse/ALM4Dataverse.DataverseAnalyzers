using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InvalidPluginExecutionExceptionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.UseInvalidPluginExecutionException);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeThrowStatement, SyntaxKind.ThrowStatement);
        context.RegisterSyntaxNodeAction(AnalyzeThrowExpression, SyntaxKind.ThrowExpression);
    }

    private static void AnalyzeThrowStatement(SyntaxNodeAnalysisContext context)
    {
        var throwStatement = (ThrowStatementSyntax)context.Node;
        if (throwStatement.Expression is not null)
        {
            AnalyzeThrownExpression(context, throwStatement, throwStatement.Expression);
        }
    }

    private static void AnalyzeThrowExpression(SyntaxNodeAnalysisContext context)
    {
        var throwExpression = (ThrowExpressionSyntax)context.Node;
        AnalyzeThrownExpression(context, throwExpression, throwExpression.Expression);
    }

    private static void AnalyzeThrownExpression(SyntaxNodeAnalysisContext context, SyntaxNode node, ExpressionSyntax expression)
    {
        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(node, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var type = context.SemanticModel.GetTypeInfo(expression, context.CancellationToken).Type;
        if (type is null || AnalyzerHelpers.IsType(type, AnalyzerHelpers.InvalidPluginExecutionExceptionType))
        {
            return;
        }

        var current = type;
        var isException = false;
        while (current is not null)
        {
            if (current.ToDisplayString() == "System.Exception")
            {
                isException = true;
                break;
            }

            current = current.BaseType;
        }

        if (isException)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.UseInvalidPluginExecutionException, expression.GetLocation(), type.Name));
        }
    }
}
