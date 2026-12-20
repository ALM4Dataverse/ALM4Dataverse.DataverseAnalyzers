using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Dataverse.Analyzers.Tests;

public sealed class DocumentationTests
{
    private const string DocumentationBaseUrl = "https://alm4dataverse.github.io/dataverse-analyzers/v0.1.0/rules/";
    private static readonly Regex MarkdownLinkPattern = new(@"\]\(([^)\s]+)\)", RegexOptions.Compiled);
    private static readonly Regex UrlPattern = new(@"https://[^)\s]+", RegexOptions.Compiled);

    [Fact]
    public void EveryRuleHasVersionedHelpLinkAndDocumentationPage()
    {
        var descriptors = GetDescriptors();
        Assert.NotEmpty(descriptors);

        foreach (var descriptor in descriptors)
        {
            var id = descriptor.Id;
            var slug = id.ToLowerInvariant();
            Assert.Equal($"{DocumentationBaseUrl}{slug}/", descriptor.HelpLinkUri);

            var pagePath = Path.Combine(FindRepoRoot(), "docs", "rules", $"{slug}.md");
            Assert.True(File.Exists(pagePath), $"Missing documentation page for {id}: {pagePath}");

            var page = File.ReadAllText(pagePath);
            Assert.StartsWith("---", page, StringComparison.Ordinal);
            Assert.Contains($"# {id}:", page, StringComparison.Ordinal);
            Assert.Contains("## Sources", page, StringComparison.Ordinal);

            var sourcesStart = page.IndexOf("## Sources", StringComparison.Ordinal);
            var sources = page[sourcesStart..];
            var urls = UrlPattern.Matches(sources).Select(match => match.Value).ToArray();
            Assert.Contains(urls, url => url.StartsWith("https://learn.microsoft.com/", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(urls, url =>
                !url.StartsWith("https://learn.microsoft.com/", StringComparison.OrdinalIgnoreCase) &&
                !url.Contains("microsoft.com/", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void RuleIndexListsEveryRule()
    {
        var descriptors = GetDescriptors();
        var indexPath = Path.Combine(FindRepoRoot(), "docs", "rules", "index.md");
        var index = File.ReadAllText(indexPath);

        foreach (var descriptor in descriptors)
        {
            Assert.Contains($"({descriptor.Id.ToLowerInvariant()}.md)", index, StringComparison.Ordinal);
        }

        var documentedRules = Directory
            .GetFiles(Path.Combine(FindRepoRoot(), "docs", "rules"), "dv*.md")
            .Select(Path.GetFileNameWithoutExtension)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        var expectedRules = descriptors
            .Select(descriptor => descriptor.Id.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expectedRules, documentedRules);
    }

    [Fact]
    public void RelativeDocumentationLinksResolveToExistingFiles()
    {
        var docsRoot = Path.Combine(FindRepoRoot(), "docs");
        var markdownFiles = Directory.GetFiles(docsRoot, "*.md", SearchOption.AllDirectories);

        foreach (var markdownFile in markdownFiles)
        {
            var content = File.ReadAllText(markdownFile);
            foreach (Match match in MarkdownLinkPattern.Matches(content))
            {
                var target = match.Groups[1].Value;
                if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith('#') ||
                    target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var pathOnly = target.Split('#', 2)[0].Split('?', 2)[0];
                if (string.IsNullOrEmpty(pathOnly))
                {
                    continue;
                }

                var resolvedPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(markdownFile)!, pathOnly));
                Assert.True(File.Exists(resolvedPath), $"Broken relative link '{target}' in {markdownFile}");
            }
        }
    }

    private static DiagnosticDescriptor[] GetDescriptors()
    {
        return typeof(ColumnSetAllColumnsAnalyzer).Assembly
            .GetTypes()
            .Where(type =>
                !type.IsAbstract &&
                typeof(DiagnosticAnalyzer).IsAssignableFrom(type) &&
                type.GetCustomAttribute<DiagnosticAnalyzerAttribute>() is not null)
            .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!)
            .SelectMany(analyzer => analyzer.SupportedDiagnostics)
            .GroupBy(descriptor => descriptor.Id, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(descriptor => descriptor.Id, StringComparer.Ordinal)
            .ToArray();
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Dataverse.Analyzers.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the repository root from the test output directory.");
    }
}
