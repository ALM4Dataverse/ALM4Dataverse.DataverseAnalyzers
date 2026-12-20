using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConnectionStringSecretAnalyzer : DiagnosticAnalyzer
{
    private static readonly string[] SecretKeys =
    {
        "ClientSecret",
        "Password",
        "SharedAccessSignature",
        "AccessToken",
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.HardCodedConnectionSecret);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeStringLiteral, SyntaxKind.StringLiteralExpression);
    }

    private static void AnalyzeStringLiteral(SyntaxNodeAnalysisContext context)
    {
        var literal = (LiteralExpressionSyntax)context.Node;
        var value = literal.Token.ValueText;
        var key = FindSecretKey(value);
        if (key is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.HardCodedConnectionSecret, literal.GetLocation(), key));
        }
    }

    private static string? FindSecretKey(string value)
    {
        foreach (var part in value.Split(';'))
        {
            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = part.Substring(0, separator).Trim();
            var secret = part.Substring(separator + 1).Trim();
            if (secret.Length == 0)
            {
                continue;
            }

            if (IsPlaceholder(secret))
            {
                continue;
            }

            if (Array.Exists(SecretKeys, candidate => string.Equals(candidate, key, StringComparison.OrdinalIgnoreCase)))
            {
                return key;
            }
        }

        return null;
    }

    private static bool IsPlaceholder(string value)
    {
        if (value.Length >= 3 && value[0] == '$' && value[1] == '(' && value[value.Length - 1] == ')')
        {
            return true;
        }

        return value.Length >= 3 && value[0] == '%' && value[value.Length - 1] == '%';
    }
}
