using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PluginRegistrationRetrieveAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.PluginRegistrationRetrieve);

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
        if (string.Equals(message?.Trim(), "Retrieve", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(message?.Trim(), "RetrieveMultiple", StringComparison.OrdinalIgnoreCase))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.PluginRegistrationRetrieve, messageArgument.Syntax.GetLocation(), message!.Trim()));
        }
    }
}
