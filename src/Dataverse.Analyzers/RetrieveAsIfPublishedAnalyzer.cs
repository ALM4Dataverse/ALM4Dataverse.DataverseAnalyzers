using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RetrieveAsIfPublishedAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.AvoidRetrieveAsIfPublished);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
    }

    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        if (!AnalyzerHelpers.IsTrueLiteral(assignment.Right))
        {
            return;
        }

        string? memberName = null;
        if (assignment.Left is MemberAccessExpressionSyntax memberAccess)
        {
            memberName = memberAccess.Name.Identifier.ValueText;
        }
        else if (assignment.Left is IdentifierNameSyntax identifier)
        {
            memberName = identifier.Identifier.ValueText;
        }

        if (memberName != "RetrieveAsIfPublished")
        {
            return;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(assignment.Left, context.CancellationToken).Symbol;
        if (symbol is IPropertySymbol property && property.Name == "RetrieveAsIfPublished")
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.AvoidRetrieveAsIfPublished, assignment.GetLocation()));
        }
    }
}
