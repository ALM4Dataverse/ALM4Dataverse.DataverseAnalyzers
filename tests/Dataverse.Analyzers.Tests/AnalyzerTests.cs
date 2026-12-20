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
        yield return Rule("DV0002", """
            using Microsoft.Xrm.Sdk.Client;
            class Sample { object Run() => new OrganizationServiceProxy("Url=https://example.test;"); }
            """);
        yield return Rule("DV0008", """
            using System;
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                void Run(IOrganizationService service, Guid[] ids)
                {
                    foreach (var id in ids)
                    {
                        service.Retrieve("account", id, new ColumnSet("name"));
                    }
                }
            }
            """);
        yield return Rule("DV0009", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run() => new ConditionExpression("name", ConditionOperator.Like, "%contoso%");
            }
            """);
        yield return Rule("DV0009", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run(FilterExpression filter)
                {
                    filter.AddCondition("name", ConditionOperator.Like, "%contoso%");
                    return "<fetch><entity name='account'><filter><condition attribute='name' operator='ends-with' value='contoso' /></filter></entity></fetch>";
                }
            }
            """);
        yield return Rule("DV0010", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run(string name) =>
                    new FetchExpression($"<fetch><entity name='account'><filter><condition attribute='name' operator='eq' value='{name}' /></filter></entity></fetch>");
            }
            """);
        yield return Rule("DV0010", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run(string name) =>
                    new FetchExpression(string.Format("<fetch><entity name='account'><filter><condition attribute='name' operator='eq' value='{0}' /></filter></entity></fetch>", name));
            }
            """);
        yield return Rule("DV0011", """
            using System;
            using Microsoft.Xrm.Sdk;
            class Sample
            {
                Guid Run(Entity entity) => entity.GetAttributeValue<EntityReference>("parentid").Id;
            }
            """);
        yield return Rule("DV0012", """
            using System;
            class Sample
            {
                Guid Run() => Guid.Parse("11111111-2222-3333-4444-555555555555");
            }
            """);
        yield return Rule("DV0013", """
            using Microsoft.Crm.Sdk.Messages;
            class Sample
            {
                object Run() => new AssignRequest();
            }
            """);
        yield return Rule("DV0014", """
            using System;
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                void Run(IOrganizationService service)
                {
                    var account = service.Retrieve("account", Guid.NewGuid(), new ColumnSet("name"));
                    account["name"] = "Contoso";
                    service.Update(account);
                }
            }
            """);
        yield return Rule("DV0015", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                QueryExpression Run() => new QueryExpression("account") { Distinct = true };
            }
            """);
        yield return Rule("DV0015", """
            class Sample
            {
                string Run() => "<fetch top='10' page='1'><entity name='account'><attribute name='name' /></entity></fetch>";
            }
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
        yield return Rule("DV0110", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "accountid,name", "step", 1, IsolationModeEnum.Sandbox)]
            class PrimaryKeyPlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0113", """
            using System;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    AppDomain.CurrentDomain.UnhandledException += OnUnhandled;
                }
                static void OnUnhandled(object sender, UnhandledExceptionEventArgs args) { }
            }
            """);
        yield return Rule("DV0114", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "name", "step", 1, IsolationModeEnum.Sandbox, Image1Name = "PreImage", Image1Attributes = "*")]
            class ImagePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0114", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "name", "step", 1, IsolationModeEnum.Sandbox, Image1Name = "PreImage")]
            class MissingImageAttributesPlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0115", """
            using System;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    try { }
                    catch (Exception) { }
                }
            }
            """);
        yield return Rule("DV0116", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider) { }
            }
            """);
        yield return Rule("DV0117", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    factory.CreateOrganizationService(null);
                }
            }
            """);
        yield return Rule("DV0118", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                    var target = (Entity)context.InputParameters["Target"];
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    var service = factory.CreateOrganizationService(context.UserId);
                    service.Update(target);
                }
            }
            """);
        yield return Rule("DV0119", """
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    var service = factory.CreateOrganizationService(context.UserId);
                    service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet("name"));
                }
            }
            """);
        yield return Rule("DV0120", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var url = "https://example.crm.dynamics.com/api/data/v9.2/accounts";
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
        yield return Rule("DV0008", """
            using System;
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                void Run(IOrganizationService service, Guid id)
                {
                    var account = service.Retrieve("account", id, new ColumnSet("name"));
                }
            }
            """);
        yield return Rule("DV0008", """
            using System;
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                void Run(IOrganizationService service)
                {
                    var query = new QueryExpression("account") { PageInfo = new PagingInfo { Count = 100, PageNumber = 1 } };
                    while (true)
                    {
                        var page = service.RetrieveMultiple(query);
                        query.PageInfo.PageNumber++;
                        if (page.Entities.Count == 0) break;
                    }
                }
            }
            """);
        yield return Rule("DV0009", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run()
                {
                    var condition = new ConditionExpression("name", ConditionOperator.Like, "contoso%");
                    var xml = "<fetch><entity name='account'><filter><condition attribute='name' operator='like' value='contoso%' /></filter></entity></fetch>";
                    return new object[] { condition, xml };
                }
            }
            """);
        yield return Rule("DV0010", """
            using System.Security;
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                object Run(string name) =>
                    new FetchExpression($"<fetch><entity name='account'><filter><condition attribute='name' operator='eq' value='{SecurityElement.Escape(name)}' /></filter></entity></fetch>");
            }
            """);
        yield return Rule("DV0010", """
            class Sample
            {
                string Run(string baseUrl) => baseUrl + "?$select=name";
            }
            """);
        yield return Rule("DV0011", """
            using System;
            using Microsoft.Xrm.Sdk;
            class Sample
            {
                Guid Run(Entity entity) => entity.GetAttributeValue<EntityReference>("parentid")?.Id ?? Guid.Empty;
            }
            """);
        yield return Rule("DV0012", """
            using System;
            class Sample
            {
                Guid Run() => Guid.Empty;
                string Id = "not-a-guid";
            }
            """);
        yield return Rule("DV0012", """
            using System.Runtime.InteropServices;
            [Guid("11111111-2222-3333-4444-555555555555")]
            class ComVisibleSample { }
            """);
        yield return Rule("DV0013", """
            using Microsoft.Xrm.Sdk;
            class Sample
            {
                object Run() => new OrganizationRequest("Update");
            }
            """);
        yield return Rule("DV0014", """
            using System;
            using Microsoft.Xrm.Sdk;
            class Sample
            {
                void Run(IOrganizationService service)
                {
                    var update = new Entity("account", Guid.NewGuid());
                    update["name"] = "Contoso";
                    service.Update(update);
                }
            }
            """);
        yield return Rule("DV0015", """
            using Microsoft.Xrm.Sdk.Query;
            class Sample
            {
                QueryExpression Run()
                {
                    var query = new QueryExpression("account") { Distinct = true };
                    query.AddOrder(OrderType.Ascending, "name");
                    return query;
                }
            }
            """);
        yield return Rule("DV0015", """
            class Sample
            {
                string Run() => "<fetch distinct='true'><entity name='account'><attribute name='name' /><order attribute='name' /></entity></fetch>";
            }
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
        yield return Rule("DV0110", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "creditlimit,name", "step", 1, IsolationModeEnum.Sandbox)]
            class ValidPlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0113", """
            using System;
            class Outer
            {
                void Run() { AppDomain.CurrentDomain.UnhandledException += OnUnhandled; }
                static void OnUnhandled(object sender, UnhandledExceptionEventArgs args) { }
            }
            """);
        yield return Rule("DV0114", """
            using DynamicsCrm.DevKit.Analyzers;
            using Microsoft.Xrm.Sdk;
            [CrmPluginRegistration("Update", "account", StageEnum.PostOperation, ExecutionModeEnum.Synchronous, "name", "step", 1, IsolationModeEnum.Sandbox, Image1Name = "PreImage", Image1Attributes = "name")]
            class ImagePlugin : IPlugin { public void Execute(System.IServiceProvider serviceProvider) { } }
            """);
        yield return Rule("DV0115", """
            using System;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    try { }
                    catch (Exception) { throw; }
                }
            }
            """);
        yield return Rule("DV0116", """
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var trace = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
                    trace.Trace("ok");
                }
            }
            """);
        yield return Rule("DV0117", """
            using System;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    factory.CreateOrganizationService(Guid.NewGuid());
                }
            }
            """);
        yield return Rule("DV0118", """
            using System;
            using Microsoft.Xrm.Sdk;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    var service = factory.CreateOrganizationService(Guid.NewGuid());
                    var update = new Entity("account", Guid.NewGuid());
                    service.Update(update);
                }
            }
            """);
        yield return Rule("DV0119", """
            using System;
            using Microsoft.Xrm.Sdk;
            using Microsoft.Xrm.Sdk.Query;
            class SamplePlugin : IPlugin
            {
                public void Execute(System.IServiceProvider serviceProvider)
                {
                    var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                    var service = factory.CreateOrganizationService(Guid.NewGuid());
                    service.Retrieve("contact", Guid.NewGuid(), new ColumnSet("name"));
                }
            }
            """);
        yield return Rule("DV0120", """
            class Sample
            {
                string Url = "https://example.crm.dynamics.com/api/data/v9.2/accounts";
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
