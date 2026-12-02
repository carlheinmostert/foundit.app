namespace FoundIt.Api.Mcp;

/// <summary>
/// Holds the resolved account ID for MCP tool invocations.
/// Registered as a scoped service and populated by the MCP API key
/// authentication middleware from the <c>Mcp:AccountId</c> config setting.
/// </summary>
public class McpAccountContext
{
    public Guid AccountId { get; set; }
}
