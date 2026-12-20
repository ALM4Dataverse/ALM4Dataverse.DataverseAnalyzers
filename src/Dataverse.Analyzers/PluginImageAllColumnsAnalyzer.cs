using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginImageAllColumnsAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginImageAllColumns);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (!AnalyzerHelpers.IsCrmPluginRegistrationAttribute(attribute))
        {
            return;
        }

        CheckImage(context, attribute, 1);
        CheckImage(context, attribute, 2);
    }

    private static void CheckImage(SyntaxNodeAnalysisContext context, AttributeSyntax attribute, int imageNumber)
    {
        var nameArgument = AnalyzerHelpers.FindAttributeArgument(
            attribute,
            -1,
            $"Image{imageNumber}Name",
            context.SemanticModel,
            context.CancellationToken);
        if (nameArgument is null)
        {
            return;
        }

        var alias = AnalyzerHelpers.GetConstantString(nameArgument.Syntax.Expression, context.SemanticModel, context.CancellationToken);
        if (alias is null || string.IsNullOrWhiteSpace(alias))
        {
            return;
        }

        var imageAlias = alias.Trim();
        var attributesArgument = AnalyzerHelpers.FindAttributeArgument(
            attribute,
            -1,
            $"Image{imageNumber}Attributes",
            context.SemanticModel,
            context.CancellationToken);
        if (attributesArgument is null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.PluginImageAllColumns,
                attribute.GetLocation(),
                imageAlias));
            return;
        }

        var attributesValue = AnalyzerHelpers.GetConstantString(attributesArgument.Syntax.Expression, context.SemanticModel, context.CancellationToken);
        if (attributesValue is null)
        {
            return;
        }

        var trimmed = attributesValue.Trim();
        if (trimmed.Length == 0 || trimmed == "*")
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.PluginImageAllColumns,
                attributesArgument.Syntax.GetLocation(),
                imageAlias));
        }
    }
}
