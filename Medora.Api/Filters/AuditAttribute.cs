namespace Medora.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class AuditAttribute(string process) : Attribute
{
    public string Process { get; } = process;
    public string? ResourceType { get; init; }
    public string? ResourceIdRouteKey { get; init; }
    public bool Critical { get; init; }
}