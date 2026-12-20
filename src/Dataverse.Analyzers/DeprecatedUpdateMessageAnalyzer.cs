using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DeprecatedUpdateMessageAnalyzer : DiagnosticAnalyzer
{
    private static readonly HashSet<string> DeprecatedTypeNames = new(StringComparer.Ordinal)
    {
        "AssignRequest",
        "SetStateRequest",
        "SetParentSystemUserRequest",
        "SetParentTeamRequest",
        "SetParentBusinessUnitRequest",
        "SetBusinessEquipmentRequest",
        "SetBusinessSystemUserRequest",
        "SetBusinessUnitRequest",
    };

    private static readonly HashSet<string> DeprecatedMessageNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Assign",
        "SetState",
        "SetParentSystemUser",
        "SetParentTeam",
        "SetParentBusinessUnit",
        "SetBusinessEquipment",
        "SetBusinessSystemUser",
        "SetBusinessUnit",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.DeprecatedUpdateMessage);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreation, SyntaxKind.ObjectCreationExpression);
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        var creation = (ObjectCreationExpressionSyntax)context.Node;
        var type = context.SemanticModel.GetTypeInfo(creation, context.CancellationToken).Type;
        if (type is null)
        {
            return;
        }

        if (type.ContainingNamespace?.ToDisplayString() == "Microsoft.Crm.Sdk.Messages" &&
            DeprecatedTypeNames.Contains(type.Name))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DeprecatedUpdateMessage,
                creation.GetLocation(),
                type.Name));
            return;
        }

        if (type.ToDisplayString() == "Microsoft.Xrm.Sdk.OrganizationRequest" &&
            creation.ArgumentList is { Arguments.Count: > 0 } argumentList)
        {
            var messageName = AnalyzerHelpers.GetConstantString(
                argumentList.Arguments[0].Expression,
                context.SemanticModel,
                context.CancellationToken);
            if (messageName is not null && DeprecatedMessageNames.Contains(messageName))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.DeprecatedUpdateMessage,
                    creation.GetLocation(),
                    $"OrganizationRequest(\"{messageName}\")"));
            }
        }
    }
}
