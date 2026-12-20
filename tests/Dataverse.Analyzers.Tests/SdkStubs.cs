namespace Dataverse.Analyzers.Tests;

internal static class SdkStubs
{
    public const string Source = """
#nullable disable
using System;
using System.Threading.Tasks;

namespace Microsoft.Xrm.Sdk
{
    public interface IPlugin { void Execute(IServiceProvider serviceProvider); }
    public interface IPluginExecutionContext { int Depth { get; } Guid PrimaryEntityId { get; } string MessageName { get; } }
    public interface IOrganizationService { }
    public interface IOrganizationServiceFactory { IOrganizationService CreateOrganizationService(Guid? userId); }
    public interface ITracingService { void Trace(string format, params object[] args); }
    public class Entity { public Entity(string logicalName) { } public Entity(string logicalName, Guid id) { } public Guid Id { get; set; } }
    public class EntityReference { public EntityReference(string logicalName, Guid id) { } }
    public class OptionSetValue { public int Value { get; set; } }
    public class InvalidPluginExecutionException : Exception
    {
        public InvalidPluginExecutionException(string message = null) : base(message) { }
        public InvalidPluginExecutionException(string message, Exception inner) : base(message, inner) { }
    }
}

namespace Microsoft.Xrm.Sdk.Query
{
    public enum ConditionOperator { Equal }
    public enum OrderType { Ascending }
    public class ColumnSet
    {
        public ColumnSet() { }
        public ColumnSet(bool allColumns) { AllColumns = allColumns; }
        public ColumnSet(params string[] columns) { }
        public bool AllColumns { get; set; }
        public ColumnSet AddColumn(string column) => this;
        public ColumnSet AddColumns(params string[] columns) => this;
    }
    public class FilterExpression
    {
        public FilterExpression AddCondition(string attributeName, ConditionOperator conditionOperator, object value = null) => this;
    }
    public class ConditionExpression
    {
        public ConditionExpression(string attributeName, ConditionOperator conditionOperator, object value = null) { AttributeName = attributeName; }
        public string AttributeName { get; set; }
    }
    public class OrderExpression
    {
        public OrderExpression(OrderType orderType, string attributeName) { AttributeName = attributeName; }
        public string AttributeName { get; set; }
    }
    public class QueryExpression
    {
        public QueryExpression(string entityName) { }
        public ColumnSet ColumnSet { get; set; } = new ColumnSet();
        public FilterExpression Criteria { get; } = new FilterExpression();
        public QueryExpression AddOrder(OrderType orderType, string attributeName) => this;
        public LinkEntity AddLink(string linkToEntityName, string linkFromAttributeName, string linkToAttributeName) =>
            new LinkEntity(linkToEntityName, linkFromAttributeName, linkToAttributeName);
    }
    public class LinkEntity
    {
        public LinkEntity(string linkToEntityName, string linkFromAttributeName, string linkToAttributeName)
        {
            LinkFromAttributeName = linkFromAttributeName;
            LinkToAttributeName = linkToAttributeName;
        }
        public string LinkFromAttributeName { get; set; }
        public string LinkToAttributeName { get; set; }
        public LinkEntity AddLink(string linkToEntityName, string linkFromAttributeName, string linkToAttributeName) =>
            new LinkEntity(linkToEntityName, linkFromAttributeName, linkToAttributeName);
    }
}

namespace Microsoft.Xrm.Sdk.Messages
{
    public class ExecuteMultipleRequest { }
    public class ExecuteTransactionRequest { }
    public class CreateMultipleRequest { }
    public class UpdateMultipleRequest { }
    public class UpsertMultipleRequest { }
    public class RetrieveEntityRequest
    {
        public string LogicalName { get; set; }
        public bool RetrieveAsIfPublished { get; set; }
    }
}

namespace Microsoft.PowerPlatform.Dataverse.Client
{
    public class ServiceClient : IDisposable
    {
        public ServiceClient(string connectionString) { }
        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }
}

namespace Microsoft.Xrm.Tooling.Connector
{
    public class CrmServiceClient
    {
        public CrmServiceClient(string connectionString) { }
    }
}

namespace System.Activities
{
    public class Activity { }
    public class CodeActivity : Activity { protected virtual void Execute(CodeActivityContext context) { } }
    public class CodeActivityContext { }
    public class NativeActivity : Activity { }
}

namespace DynamicsCrm.DevKit.Analyzers
{
    public enum StageEnum { PreOperation, PostOperation }
    public enum ExecutionModeEnum { Synchronous, Asynchronous }
    public enum IsolationModeEnum { Sandbox }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public sealed class CrmPluginRegistrationAttribute : Attribute
    {
        public CrmPluginRegistrationAttribute(string message, string entity, StageEnum stage, ExecutionModeEnum mode) { }
        public CrmPluginRegistrationAttribute(string message, string entity, StageEnum stage, ExecutionModeEnum mode, string filteringAttributes, string stepName, int executionOrder, IsolationModeEnum isolationMode) { }
    }
}
""";
}
