using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HardCodedGuidAnalyzer : DiagnosticAnalyzer
{
    private const string AllowedGuidsKey = "dotnet_diagnostic.DV0012.allowed_guids";

    private static readonly Regex GuidPattern = new(
        @"^\{?[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\}?$",
        RegexOptions.Compiled);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.HardCodedGuid);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeStringLiteral, SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        if (literal.Token.Value is not string value ||
            !GuidPattern.IsMatch(value) ||
            !Guid.TryParse(value, out var guid) ||
            guid == Guid.Empty)
        {
            return;
        }

        if (AnalyzerHelpers.IsInTestFile(literal.SyntaxTree) ||
            literal.Ancestors().OfType<AttributeSyntax>().Any(attribute =>
                attribute.Name.ToString().IndexOf("Guid", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            return;
        }

        var allowed = ParseAllowedGuids(AnalyzerHelpers.TryGetAnalyzerConfigValue(context, AllowedGuidsKey));
        if (allowed.Contains(guid))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.HardCodedGuid,
            literal.GetLocation(),
            guid.ToString("D")));
    }

    private static HashSet<Guid> ParseAllowedGuids(string? value)
    {
        var result = new HashSet<Guid>();
        var nonNull = value;
        var trimmed = nonNull?.Trim();
        if (trimmed is null || string.IsNullOrWhiteSpace(trimmed))
        {
            return result;
        }

        var parts = trimmed.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (Guid.TryParse(part.Trim(), out var guid))
            {
                result.Add(guid);
            }
        }

        return result;
    }
}
