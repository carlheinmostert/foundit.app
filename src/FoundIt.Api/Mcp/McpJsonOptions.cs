using System.Text.Json;
using System.Text.Json.Serialization;

namespace FoundIt.Api.Mcp;

/// <summary>
/// Shared serializer options for MCP tool responses.
/// </summary>
internal static class McpJsonOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() },
    };
}
