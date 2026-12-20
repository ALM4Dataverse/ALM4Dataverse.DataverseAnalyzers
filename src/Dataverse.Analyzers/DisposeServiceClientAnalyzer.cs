using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DisposeServiceClientAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.ServiceClientShouldBeDisposed);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var objectCreation = (ObjectCreationExpressionSyntax)context.Node;
        var type = context.SemanticModel.GetTypeInfo(objectCreation, context.CancellationToken).Type;
        if (!AnalyzerHelpers.IsType(type, AnalyzerHelpers.ServiceClientType))
        {
            return;
        }

        if (AnalyzerHelpers.IsInUsingScope(objectCreation) || AnalyzerHelpers.IsDirectlyReturned(objectCreation))
        {
            return;
        }

        string? variableName = null;
        if (objectCreation.Parent is EqualsValueClauseSyntax equalsValue &&
            equalsValue.Parent is VariableDeclaratorSyntax declarator)
        {
            if (declarator.Parent?.Parent is FieldDeclarationSyntax)
            {
                return;
            }

            if (declarator.Parent?.Parent is LocalDeclarationStatementSyntax localDeclaration &&
                localDeclaration.UsingKeyword != default)
            {
                return;
            }

            variableName = declarator.Identifier.ValueText;
        }
        else if (objectCreation.Parent is AssignmentExpressionSyntax assignment &&
                 assignment.Right == objectCreation &&
                 assignment.Left is IdentifierNameSyntax identifier)
        {
            var symbol = context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol;
            if (symbol is not ILocalSymbol)
            {
                return;
            }

            variableName = identifier.Identifier.ValueText;
        }
        else
        {
            return;
        }

        if (IsDisposedOrReturned(objectCreation, variableName))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ServiceClientShouldBeDisposed, objectCreation.GetLocation()));
    }

    private static bool IsDisposedOrReturned(SyntaxNode node, string variableName)
    {
        var member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (member is null)
        {
            return false;
        }

        foreach (var invocation in member.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is MemberAccessExpressionSyntax memberAccess &&
                memberAccess.Expression is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == variableName &&
                (memberAccess.Name.Identifier.ValueText == "Dispose" || memberAccess.Name.Identifier.ValueText == "DisposeAsync"))
            {
                return true;
            }
        }

        foreach (var returnStatement in member.DescendantNodes().OfType<ReturnStatementSyntax>())
        {
            if (returnStatement.Expression is IdentifierNameSyntax identifier &&
                identifier.Identifier.ValueText == variableName)
            {
                return true;
            }
        }

        return false;
    }
}
