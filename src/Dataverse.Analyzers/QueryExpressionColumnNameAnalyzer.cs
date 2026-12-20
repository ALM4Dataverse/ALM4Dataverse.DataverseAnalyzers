using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Dataverse.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class QueryExpressionColumnNameAnalyzer : DiagnosticAnalyzer
{
    private const string QueryNamespace = "Microsoft.Xrm.Sdk.Query";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.QueryExpressionHardCodedColumn);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeArgument, OperationKind.Argument);
        context.RegisterOperationAction(AnalyzeAssignment, OperationKind.SimpleAssignment);
    }

    private static void AnalyzeArgument(OperationAnalysisContext context)
    {
        var argument = (IArgumentOperation)context.Operation;
        if (argument.Parameter is { ContainingSymbol: IMethodSymbol method } parameter &&
            IsColumnParameter(method, parameter))
        {
            ReportHardCodedColumns(context, argument.Value);
        }
    }

    private static bool IsColumnParameter(IMethodSymbol method, IParameterSymbol parameter)
    {
        var type = method.ContainingType;
        if (type?.ContainingNamespace?.ToDisplayString() != QueryNamespace)
        {
            return false;
        }

        return (type.Name, method.Name) switch
        {
            ("ColumnSet", ".ctor" or "AddColumn" or "AddColumns") =>
                parameter.Type.SpecialType == SpecialType.System_String ||
                parameter.Type is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String },
            ("FilterExpression", "AddCondition") or
            ("ConditionExpression", ".ctor") or
            ("OrderExpression", ".ctor") => parameter.Name == "attributeName",
            ("QueryExpression", "AddOrder") => parameter.Name == "attributeName",
            ("QueryExpression", "AddLink") or
            ("LinkEntity", ".ctor") or
            ("LinkEntity", "AddLink") => parameter.Name is "linkFromAttributeName" or "linkToAttributeName",
            _ => false,
        };
    }

    private static void AnalyzeAssignment(OperationAnalysisContext context)
    {
        var assignment = (ISimpleAssignmentOperation)context.Operation;
        if (assignment.Target is not IPropertyReferenceOperation { Property: var property })
        {
            return;
        }

        var type = property.ContainingType;
        if (type?.ContainingNamespace?.ToDisplayString() == QueryNamespace &&
            (type.Name, property.Name) is
            ("ConditionExpression" or "OrderExpression", "AttributeName") or
            ("LinkEntity", "LinkFromAttributeName" or "LinkToAttributeName"))
        {
            ReportHardCodedColumns(context, assignment.Value);
        }
    }

    private static void ReportHardCodedColumns(OperationAnalysisContext context, IOperation value)
    {
        // Only report literal string column names. Generated early-bound constants
        // (for example Account.Fields.Name) are also compile-time constants, so
        // checking ConstantValue alone would flag the recommended pattern too.
        if (value is ILiteralOperation &&
            value.ConstantValue is { HasValue: true, Value: string column })
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.QueryExpressionHardCodedColumn, value.Syntax.GetLocation(), column));
        }
        else if (value is IArrayCreationOperation { Initializer: { } initializer })
        {
            foreach (var element in initializer.ElementValues)
            {
                ReportHardCodedColumns(context, element);
            }
        }
    }
}
