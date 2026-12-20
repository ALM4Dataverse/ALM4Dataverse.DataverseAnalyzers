using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginRegistrationFilteringAttributesAnalyzer : DiagnosticAnalyzer
{
    private static readonly string[] UpdateMessages = { "update", "updatemultiple", "onexternalupdated" };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginRegistrationFilteringAttributes);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (!AnalyzerHelpers.IsCrmPluginRegistrationAttribute(attribute) || attribute.ArgumentList is null)
        {
            return;
        }

        var messageArgument = AnalyzerHelpers.FindAttributeArgument(attribute, 0, "message", context.SemanticModel, context.CancellationToken);
        if (messageArgument is null)
        {
            return;
        }

        var message = AnalyzerHelpers.GetConstantString(messageArgument.Syntax.Expression, context.SemanticModel, context.CancellationToken);
        if (message is null)
        {
            return;
        }

        message = message.Trim();
        if (!Array.Exists(UpdateMessages, candidate => string.Equals(candidate, message, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var filteringArgument = AnalyzerHelpers.FindAttributeArgument(attribute, 4, "filteringAttributes", context.SemanticModel, context.CancellationToken);
        if (filteringArgument is null)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginRegistrationFilteringAttributes, attribute.GetLocation(), message, "filtering attributes are missing"));
            return;
        }

        var filteringValue = AnalyzerHelpers.GetConstantString(filteringArgument.Syntax.Expression, context.SemanticModel, context.CancellationToken);
        if (filteringValue is null)
        {
            return;
        }

        var trimmed = filteringValue.Trim();
        if (trimmed.Length == 0 || trimmed == "*")
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginRegistrationFilteringAttributes, filteringArgument.Syntax.GetLocation(), message, "filtering attributes are empty or '*'"));
            return;
        }

        var entityArgument = AnalyzerHelpers.FindAttributeArgument(attribute, 1, "entity", context.SemanticModel, context.CancellationToken);
        if (entityArgument is null)
        {
            return;
        }

        var entity = AnalyzerHelpers.GetConstantString(entityArgument.Syntax.Expression, context.SemanticModel, context.CancellationToken);
        if (entity is null || string.IsNullOrWhiteSpace(entity))
        {
            return;
        }

        var primaryKey = entity.Trim() + "id";
        foreach (var attributeName in trimmed.Split(','))
        {
            if (string.Equals(attributeName.Trim(), primaryKey, StringComparison.OrdinalIgnoreCase))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.PluginRegistrationFilteringAttributes,
                    filteringArgument.Syntax.Expression.GetLocation(),
                    message,
                    $"the primary key '{primaryKey}' is always included"));
                return;
            }
        }
    }
}
