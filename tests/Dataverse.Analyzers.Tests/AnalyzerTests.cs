using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Dataverse.Analyzers.Tests;

public sealed class AnalyzerTests
{
    public static IEnumerable<object[]> PositiveCases()
    {
        yield return Rule("DV0001", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample { void Run() { var set = new ColumnSet(true); var xml = "<fetch><entity name='account'><all-attributes /></entity></fetch>"; } }
            """);
        yield return Rule("DV0002", """
            using Microsoft.Xrm.Tooling.Connector;
            class Sample { object Run() => new CrmServiceClient("Url=https://example.test;"); }
            """);
        yield return Rule("DV0003", """
            class Sample { string Run() => "AuthType=ClientSecret;Url=https://example.test;ClientSecret=not-a-real-secret;"; }
            """);
        yield return Rule("DV0004", """
            class Sample { string Run() => "AuthType=OAuth;Url=https://example.crm.dynamics.com;"; }
            """);
        yield return Rule("DV0005", """
            using Microsoft.PowerPlatform.Dataverse.Client;
            class Sample { void Run() { var client = new ServiceClient("example"); } }
            """);
        yield return Rule("DV0006", """
            using Microsoft.Xrm.Sdk.Messages;
            class Sample { object Run() => new RetrieveEntityRequest { LogicalName = "account", RetrieveAsIfPublished = true }; }
            """);
        yield return Rule("DV0007", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                QueryExpression Run()
                {
                    var query = new QueryExpression("account") { ColumnSet = new ColumnSet("name") };
                    query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                    return query;
                }
            }
            """);
        yield return Rule("DV0101", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                private int _state;
                public void Execute(System.IServiceProvider serviceProvider) { _state = 1; }
            }
            """);
        yield return Rule("DV0102", """
            using System.Threading.Tasks;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { Task.Run(() => { }); }
            }
            """);
        yield return Rule("DV0103", """
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Messages;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var request = new ExecuteMultipleRequest(); }
            }
            """);
        yield return Rule("DV0104", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var text = System.IO.File.ReadAllText("example.txt"); }
            }
            """);
        yield return Rule("DV0105", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { System.Console.WriteLine("message"); }
            }
            """);
        yield return Rule("DV0106", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { throw new System.Exception("failure"); }
            }
            """);
        yield return Rule("DV0107", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { }
            }
            """);
        yield return Rule("DV0108", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var client = new System.Net.Http.HttpClient(); }
            }
            """);
        yield return Rule("DV0109", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var client = new System.Net.Http.HttpClient();
                    client.Timeout = System.TimeSpan.FromSeconds(15);
                }
            }
            """);
        yield return Rule("DV0110", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "*", "step", 1, IsolationModeEnum.Sandbox)]
            class SamplePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0111", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("RetrieveMultiple", "account", StageEnum.PreOperation, ExecutionModeEnum.Synchronous, "name", "step", 1, IsolationModeEnum.Sandbox)]
            class SamplePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0112", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var value = System.Threading.Tasks.Task.FromResult(1).Result;
                }
            }
            """);
    }

    public static IEnumerable<object[]> NegativeCases()
    {
        yield return Rule("DV0001", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample { void Run() { var set = new ColumnSet("name"); } }
            """);
        yield return Rule("DV0002", """
            using Microsoft.PowerPlatform.Dataverse.Client;
            class Sample { object Run() => new ServiceClient("Url=https://example.test;"); }
            """);
        yield return Rule("DV0003", """
            using System;
            class Sample { string Run() => Environment.GetEnvironmentVariable("DATAVERSE_CONNECTION") ?? "AuthType=ClientSecret;ClientSecret=$(ClientSecret);"; }
            """);
        yield return Rule("DV0004", """
            using System;
            class Sample { string Run() => Environment.GetEnvironmentVariable("DATAVERSE_CONNECTION") ?? "AuthType=OAuth;"; }
            """);
        yield return Rule("DV0005", """
            using Microsoft.PowerPlatform.Dataverse.Client;
            class Sample { void Run() { using var client = new ServiceClient("example"); } }
            """);
        yield return Rule("DV0006", """
            using Microsoft.Xrm.Sdk.Messages;
            class Sample { object Run() => new RetrieveEntityRequest { LogicalName = "account", RetrieveAsIfPublished = false }; }
            """);
        yield return Rule("DV0007", """
            using Microsoft.Xrm.Sdk.Query;
            class GeneratedAccount
            {
                public const string EntityLogicalName = "account";
                public static class Fields { public const string Name = "name"; public const string StateCode = "statecode"; }
            }
            class Sample
            {
                QueryExpression Run()
                {
                    var query = new QueryExpression(GeneratedAccount.EntityLogicalName)
                    {
                        ColumnSet = new ColumnSet(GeneratedAccount.Fields.Name)
                    };
                    query.Criteria.AddCondition(GeneratedAccount.Fields.StateCode, ConditionOperator.Equal, 0);
                    return query;
                }
            }
            """);
        yield return Rule("DV0101", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                private readonly string _name;
                public SamplePlugin(string name) { _name = name; }
                public void Execute(System.IServiceProvider serviceProvider) { var local = 1; }
            }
            """);
        yield return Rule("DV0102", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var value = 1; }
            }
            """);
        yield return Rule("DV0103", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var request = new object(); }
            }
            """);
        yield return Rule("DV0104", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { var stream = new System.IO.MemoryStream(); }
            }
            """);
        yield return Rule("DV0105", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
                    tracing.Trace("message");
                }
            }
            """);
        yield return Rule("DV0106", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { throw new InvalidPluginExecutionException("failure"); }
            }
            """);
        yield return Rule("DV0107", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                    if (context.Depth > 1) return;
                }
            }
            """);
        yield return Rule("DV0108", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var client = new System.Net.Http.HttpClient { Timeout = System.TimeSpan.FromSeconds(15) };
                }
            }
            """);
        yield return Rule("DV0109", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var client = new System.Net.Http.HttpClient();
                    client.DefaultRequestHeaders.ConnectionClose = true;
                }
            }
            """);
        yield return Rule("DV0110", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "creditlimit,name", "step", 1, IsolationModeEnum.Sandbox)]
            class UpdatePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            [CrmPluginRegistration("Create", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "", "step", 1, IsolationModeEnum.Sandbox)]
            class CreatePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0111", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "name", "step", 1, IsolationModeEnum.Sandbox)]
            class SamplePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0112", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var task = System.Threading.Tasks.Task.FromResult(1);
                }
            }
            """);
    }

    [Theory]
    [MemberData(nameof(PositiveCases))]
    public async Task ReportsRuleOnProblematicCode(string ruleId, string source)
    {
        var diagnostics = await GetAnalyzerDiagnosticsAsync(ruleId, source);
        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == ruleId);
    }

    [Theory]
    [MemberData(nameof(NegativeCases))]
    public async Task DoesNotReportRuleOnCorrectedCode(string ruleId, string source)
    {
        var diagnostics = await GetAnalyzerDiagnosticsAsync(ruleId, source);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == ruleId);
    }

    private static object[] Rule(string ruleId, string source) => new object[] { ruleId, source };

    private static async Task<ImmutableArray<Diagnostic>> GetAnalyzerDiagnosticsAsync(string ruleId, string source)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var sourceTree = CSharpSyntaxTree.ParseText(source, parseOptions, path: "Source.cs");
        var stubsTree = CSharpSyntaxTree.ParseText(SdkStubs.Source, parseOptions, path: "SdkStubs.cs");
        var compilation = CSharpCompilation.Create(
            "AnalyzerTest",
            new[] { sourceTree, stubsTree },
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable));

        var errors = compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.True(
            errors.Length == 0,
            "Test snippet did not compile:\n" + string.Join("\n", errors.Select(error => error.ToString())));

        var analyzer = CreateAnalyzer(ruleId);
        var withAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create(analyzer));
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    private static DiagnosticAnalyzer CreateAnalyzer(string ruleId)
    {
        var analyzerType = typeof(ColumnSetAllColumnsAnalyzer).Assembly
            .GetTypes()
            .Where(type => !type.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(type))
            .Single(type =>
            {
                var analyzer = (DiagnosticAnalyzer)Activator.CreateInstance(type)!;
                return analyzer.SupportedDiagnostics.Any(descriptor => descriptor.Id == ruleId);
            });
        return (DiagnosticAnalyzer)Activator.CreateInstance(analyzerType)!;
    }

    private static ImmutableArray<MetadataReference> GetReferences()
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        return trustedAssemblies
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();
    }
}
