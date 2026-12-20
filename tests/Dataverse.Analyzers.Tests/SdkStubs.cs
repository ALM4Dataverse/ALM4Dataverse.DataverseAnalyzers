namespace Dataverse.Analyzers.Tests;

internal static class SdkStubs
{
    public const string Source = """
#nullable disable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Microsoft.Xrm.Sdk
{
    public interface IPlugin { void Execute(IServiceProvider serviceProvider); }
    public interface IPluginExecutionContext
    {
        int Depth { get; }
        int Stage { get; }
        int Mode { get; }
        Guid PrimaryEntityId { get; }
        string PrimaryEntityName { get; }
        string MessageName { get; }
        Guid UserId { get; }
        Guid InitiatingUserId { get; }
        ParameterCollection InputParameters { get; }
        EntityImageCollection PreEntityImages { get; }
        EntityImageCollection PostEntityImages { get; }
    }
    public class ParameterCollection
    {
        public object this[string key] { get => null; set { } }
        public bool Contains(string key) => false;
        public bool TryGetValue(string key, out object value) { value = null; return false; }
    }
    public class EntityImageCollection
    {
        public Entity this[string key] => null;
        public bool Contains(string key) => false;
    }
    public interface IOrganizationService
    {
        Guid Create(Entity entity);
        Entity Retrieve(string entityName, Guid id, Query.ColumnSet columnSet);
        EntityCollection RetrieveMultiple(Query.QueryBase query);
        void Update(Entity entity);
        void Delete(string entityName, Guid id);
        OrganizationResponse Execute(OrganizationRequest request);
    }
    public interface IOrganizationServiceFactory { IOrganizationService CreateOrganizationService(Guid? userId); }
    public interface ITracingService { void Trace(string format, params object[] args); }
    public class Entity
    {
        public Entity(string logicalName) { LogicalName = logicalName; }
        public Entity(string logicalName, Guid id) { LogicalName = logicalName; Id = id; }
        public string LogicalName { get; }
        public Guid Id { get; set; }
        public Dictionary<string, object> Attributes { get; } = new Dictionary<string, object>();
        public object this[string attributeName] { get => null; set { } }
        public bool Contains(string attributeName) => false;
        public T GetAttributeValue<T>(string attributeLogicalName) => default;
    }
    public class EntityCollection
    {
        public List<Entity> Entities { get; } = new List<Entity>();
        public int TotalRecordCount { get; set; }
    }
    public class EntityReference
    {
        public EntityReference(string logicalName, Guid id) { LogicalName = logicalName; Id = id; }
        public string LogicalName { get; }
        public Guid Id { get; }
        public string Name { get; set; }
    }
    public class OptionSetValue { public int Value { get; set; } }
    public class Money { public decimal Value { get; set; } }
    public class AliasedValue { public object Value { get; set; } }
    public class OrganizationRequest
    {
        public OrganizationRequest() { }
        public OrganizationRequest(string requestName) { RequestName = requestName; }
        public string RequestName { get; set; }
    }
    public class OrganizationResponse { }
    public class InvalidPluginExecutionException : Exception
    {
        public InvalidPluginExecutionException(string message = null) : base(message) { }
        public InvalidPluginExecutionException(string message, Exception inner) : base(message, inner) { }
    }
}

namespace Microsoft.Xrm.Sdk.Query
{
    public enum ConditionOperator { Equal, NotEqual, Like, NotLike, EndsWith, DoesNotEndWith, BeginsWith, Contains, In }
    public enum OrderType { Ascending, Descending }
    public class QueryBase { }
    public class ColumnSet
    {
        public ColumnSet() { }
        public ColumnSet(bool allColumns) { AllColumns = allColumns; }
        public ColumnSet(params string[] columns) { }
        public bool AllColumns { get; set; }
        public ColumnSet AddColumn(string column) => this;
        public ColumnSet AddColumns(params string[] columns) => this;
    }
    public class ConditionExpression
    {
        public ConditionExpression(string attributeName, ConditionOperator conditionOperator, object value = null) { AttributeName = attributeName; Operator = conditionOperator; }
        public string AttributeName { get; set; }
        public ConditionOperator Operator { get; set; }
    }
    public class ConditionExpressionCollection : List<ConditionExpression> { }
    public class FilterExpression
    {
        public ConditionExpressionCollection Conditions { get; } = new ConditionExpressionCollection();
        public FilterExpression AddCondition(string attributeName, ConditionOperator conditionOperator, object value = null) { Conditions.Add(new ConditionExpression(attributeName, conditionOperator, value)); return this; }
    }
    public class OrderExpression
    {
        public OrderExpression(OrderType orderType, string attributeName) { OrderType = orderType; AttributeName = attributeName; }
        public OrderExpression(string attributeName, OrderType orderType) { OrderType = orderType; AttributeName = attributeName; }
        public OrderExpression(string attributeName, OrderType orderType, string alias) { OrderType = orderType; AttributeName = attributeName; Alias = alias; }
        public OrderExpression(string attributeName, OrderType orderType, string alias, string entityName) { OrderType = orderType; AttributeName = attributeName; Alias = alias; EntityName = entityName; }
        public string AttributeName { get; set; }
        public OrderType OrderType { get; set; }
        public string Alias { get; set; }
        public string EntityName { get; set; }
    }
    public class OrderExpressionCollection : List<OrderExpression> { }
    public class PagingInfo
    {
        public int Count { get; set; }
        public int PageNumber { get; set; }
        public string PagingCookie { get; set; }
        public bool ReturnTotalRecordCount { get; set; }
    }
    public class QueryExpression : QueryBase
    {
        public QueryExpression(string entityName) { EntityName = entityName; }
        public string EntityName { get; set; }
        public ColumnSet ColumnSet { get; set; } = new ColumnSet();
        public FilterExpression Criteria { get; } = new FilterExpression();
        public OrderExpressionCollection Orders { get; } = new OrderExpressionCollection();
        public bool Distinct { get; set; }
        public int TopCount { get; set; }
        public PagingInfo PageInfo { get; set; }
        public List<LinkEntity> LinkEntities { get; } = new List<LinkEntity>();
        public QueryExpression AddOrder(OrderType orderType, string attributeName) { Orders.Add(new OrderExpression(orderType, attributeName)); return this; }
        public QueryExpression AddOrder(string attributeName, OrderType orderType) { Orders.Add(new OrderExpression(attributeName, orderType)); return this; }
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
        public string EntityAlias { get; set; }
        public ColumnSet Columns { get; set; } = new ColumnSet();
        public OrderExpressionCollection Orders { get; } = new OrderExpressionCollection();
        public List<LinkEntity> LinkEntities { get; } = new List<LinkEntity>();
        public LinkEntity AddLink(string linkToEntityName, string linkFromAttributeName, string linkToAttributeName) =>
            new LinkEntity(linkToEntityName, linkFromAttributeName, linkToAttributeName);
    }
    public class FetchExpression : QueryBase
    {
        public FetchExpression(string query) { Query = query; }
        public string Query { get; set; }
    }
}

namespace Microsoft.Xrm.Sdk.Messages
{
    public class ExecuteMultipleRequest : OrganizationRequest { }
    public class ExecuteTransactionRequest : OrganizationRequest { }
    public class CreateMultipleRequest : OrganizationRequest { }
    public class UpdateMultipleRequest : OrganizationRequest { }
    public class UpsertMultipleRequest : OrganizationRequest { }
    public class RetrieveRequest : OrganizationRequest
    {
        public string Target { get; set; }
        public Guid Id { get; set; }
        public Microsoft.Xrm.Sdk.Query.ColumnSet ColumnSet { get; set; }
    }
    public class RetrieveMultipleRequest : OrganizationRequest { }
    public class RetrieveEntityRequest : OrganizationRequest
    {
        public string LogicalName { get; set; }
        public bool RetrieveAsIfPublished { get; set; }
    }
    public class RetrieveEntityResponse : OrganizationResponse { }
}

namespace Microsoft.Crm.Sdk.Messages
{
    public class AssignRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetStateRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetParentSystemUserRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetParentTeamRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetParentBusinessUnitRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetBusinessEquipmentRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetBusinessSystemUserRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
    public class SetBusinessUnitRequest : Microsoft.Xrm.Sdk.OrganizationRequest { }
}

namespace Microsoft.Xrm.Sdk.Client
{
    public class OrganizationServiceProxy : Microsoft.Xrm.Sdk.IOrganizationService, IDisposable
    {
        public OrganizationServiceProxy(string connectionString) { }
        public Guid Create(Microsoft.Xrm.Sdk.Entity entity) => default;
        public Microsoft.Xrm.Sdk.Entity Retrieve(string entityName, Guid id, Microsoft.Xrm.Sdk.Query.ColumnSet columnSet) => null;
        public Microsoft.Xrm.Sdk.EntityCollection RetrieveMultiple(Microsoft.Xrm.Sdk.Query.QueryBase query) => null;
        public void Update(Microsoft.Xrm.Sdk.Entity entity) { }
        public void Delete(string entityName, Guid id) { }
        public Microsoft.Xrm.Sdk.OrganizationResponse Execute(Microsoft.Xrm.Sdk.OrganizationRequest request) => null;
        public void Dispose() { }
    }
}

namespace Microsoft.PowerPlatform.Dataverse.Client
{
    public class ServiceClient : Microsoft.Xrm.Sdk.IOrganizationService, IDisposable
    {
        public ServiceClient(string connectionString) { }
        public bool IsReady { get; }
        public Guid Create(Microsoft.Xrm.Sdk.Entity entity) => default;
        public Microsoft.Xrm.Sdk.Entity Retrieve(string entityName, Guid id, Microsoft.Xrm.Sdk.Query.ColumnSet columnSet) => null;
        public Microsoft.Xrm.Sdk.EntityCollection RetrieveMultiple(Microsoft.Xrm.Sdk.Query.QueryBase query) => null;
        public void Update(Microsoft.Xrm.Sdk.Entity entity) { }
        public void Delete(string entityName, Guid id) { }
        public Microsoft.Xrm.Sdk.OrganizationResponse Execute(Microsoft.Xrm.Sdk.OrganizationRequest request) => null;
        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }
}

namespace Microsoft.Xrm.Tooling.Connector
{
    public class CrmServiceClient : Microsoft.Xrm.Sdk.IOrganizationService
    {
        public CrmServiceClient(string connectionString) { }
        public bool IsReady { get; }
        public Guid Create(Microsoft.Xrm.Sdk.Entity entity) => default;
        public Microsoft.Xrm.Sdk.Entity Retrieve(string entityName, Guid id, Microsoft.Xrm.Sdk.Query.ColumnSet columnSet) => null;
        public Microsoft.Xrm.Sdk.EntityCollection RetrieveMultiple(Microsoft.Xrm.Sdk.Query.QueryBase query) => null;
        public void Update(Microsoft.Xrm.Sdk.Entity entity) { }
        public void Delete(string entityName, Guid id) { }
        public Microsoft.Xrm.Sdk.OrganizationResponse Execute(Microsoft.Xrm.Sdk.OrganizationRequest request) => null;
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
    public enum ImageTypeEnum { PreImage, PostImage }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public sealed class CrmPluginRegistrationAttribute : Attribute
    {
        public CrmPluginRegistrationAttribute(string message, string entity, StageEnum stage, ExecutionModeEnum mode) { }
        public CrmPluginRegistrationAttribute(string message, string entity, StageEnum stage, ExecutionModeEnum mode, string filteringAttributes, string stepName, int executionOrder, IsolationModeEnum isolationMode) { }
        public string Image1Attributes { get; set; }
        public string Image1Name { get; set; }
        public ImageTypeEnum Image1Type { get; set; }
        public string Image2Attributes { get; set; }
        public string Image2Name { get; set; }
        public ImageTypeEnum Image2Type { get; set; }
    }
}
""";
}
