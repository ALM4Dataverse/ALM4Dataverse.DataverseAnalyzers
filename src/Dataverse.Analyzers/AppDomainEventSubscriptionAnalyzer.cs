using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AppDomainEventSubscriptionAnalyzer : DiagnosticAnalyzer
{
    private static readonly HashSet<string> AppDomainEvents = new(StringComparer.Ordinal)
    {
        "UnhandledException",
        "FirstChanceException",
        "AssemblyResolve",
        "TypeResolve",
        "ResourceResolve",
        "ReflectionOnlyAssemblyResolve",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.AppDomainEventSubscription);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAddAssignment, SyntaxKind.AddAssignmentExpression);
    }

    private static void AnalyzeAddAssignment(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        if (assignment.Left is not MemberAccessExpressionSyntax memberAccess)
        {
            return;
        }

        var eventName = memberAccess.Name.Identifier.ValueText;
        if (!AppDomainEvents.Contains(eventName))
        {
            return;
        }

        if (!AnalyzerHelpers.IsInsidePluginOrWorkflow(assignment, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        var eventSymbol = context.SemanticModel.GetSymbolInfo(memberAccess, context.CancellationToken).Symbol as IEventSymbol;
        var isAppDomainEvent = eventSymbol is not null
            ? AnalyzerHelpers.IsType(eventSymbol.ContainingType, AnalyzerHelpers.AppDomainType)
            : AnalyzerHelpers.IsType(
                context.SemanticModel.GetTypeInfo(memberAccess.Expression, context.CancellationToken).Type,
                AnalyzerHelpers.AppDomainType);
        if (!isAppDomainEvent)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.AppDomainEventSubscription,
            assignment.Left.GetLocation(),
            eventName));
    }
}
