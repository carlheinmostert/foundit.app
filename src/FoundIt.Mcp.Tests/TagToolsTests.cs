using System.Text.Json;
using FluentAssertions;
using FoundIt.Mcp;
using FoundIt.Mcp.Tools;
using NSubstitute;

namespace FoundIt.Mcp.Tests;

public class TagToolsTests
{
    private readonly IApiClient _apiClient = Substitute.For<IApiClient>();

    [Fact]
    public async Task ListTags_ReturnsRawJsonFromApi()
    {
        var expectedJson = """[{"id":"abc","itemId":"item1"}]""";
        _apiClient.GetStringAsync("v1/tags", Arg.Any<CancellationToken>())
            .Returns(expectedJson);

        var result = await TagTools.ListTags(_apiClient);

        result.Should().Be(expectedJson);
    }

    [Fact]
    public async Task ListTags_CallsCorrectApiPath()
    {
        _apiClient.GetStringAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns("[]");

        await TagTools.ListTags(_apiClient);

        await _apiClient.Received(1).GetStringAsync("v1/tags", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetTag_ReturnsRawJsonFromApi()
    {
        var tagId = "3fa85f64-5717-4562-b3fc-2c963f66afa6";
        var expectedJson = $$$"""{"id":"{{{tagId}}}","itemId":"item1"}""";
        _apiClient.GetStringAsync($"v1/tags/{tagId}", Arg.Any<CancellationToken>())
            .Returns(expectedJson);

        var result = await TagTools.GetTag(_apiClient, tagId);

        result.Should().Be(expectedJson);
    }

    [Fact]
    public async Task GetTag_CallsCorrectApiPathWithId()
    {
        var tagId = "test-tag-id-123";
        _apiClient.GetStringAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns("{}");

        await TagTools.GetTag(_apiClient, tagId);

        await _apiClient.Received(1).GetStringAsync($"v1/tags/{tagId}", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateTag_ReturnsSerializedJsonElement()
    {
        var itemId = "item-456";
        var responseJson = """{"id":"new-tag-id","itemId":"item-456"}""";
        _apiClient.PostAsync<JsonElement>(
                Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(JsonSerializer.Deserialize<JsonElement>(responseJson));

        var result = await TagTools.CreateTag(_apiClient, itemId);

        result.Should().Contain("new-tag-id");
        result.Should().Contain("item-456");
    }

    [Fact]
    public async Task CreateTag_PostsToCorrectPathWithItemIdInBody()
    {
        var itemId = "item-789";
        var responseJson = """{"id":"tag-1"}""";
        _apiClient.PostAsync<JsonElement>(
                Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(JsonSerializer.Deserialize<JsonElement>(responseJson));

        await TagTools.CreateTag(_apiClient, itemId);

        await _apiClient.Received(1).PostAsync<JsonElement>(
            "v1/tags",
            Arg.Is<object?>(body => body != null && body.ToString()!.Contains(itemId)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TransferTag_ReturnsSerializedJsonElement()
    {
        var tagId = "tag-to-transfer";
        var email = "recipient@example.com";
        var responseJson = """{"success":true,"transferredTo":"recipient@example.com"}""";
        _apiClient.PostAsync<JsonElement>(
                Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(JsonSerializer.Deserialize<JsonElement>(responseJson));

        var result = await TagTools.TransferTag(_apiClient, tagId, email);

        result.Should().Contain("recipient@example.com");
        result.Should().Contain("true");
    }

    [Fact]
    public async Task TransferTag_PostsToCorrectPathWithEmailInBody()
    {
        var tagId = "tag-transfer-id";
        var email = "newowner@example.com";
        var responseJson = """{"success":true}""";
        _apiClient.PostAsync<JsonElement>(
                Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(JsonSerializer.Deserialize<JsonElement>(responseJson));

        await TagTools.TransferTag(_apiClient, tagId, email);

        await _apiClient.Received(1).PostAsync<JsonElement>(
            $"v1/tags/{tagId}/transfer",
            Arg.Is<object?>(body => body != null && body.ToString()!.Contains(email)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TransferTag_IncludesTagIdInPath()
    {
        var tagId = "specific-tag-id";
        var email = "someone@example.com";
        var responseJson = """{"success":true}""";
        _apiClient.PostAsync<JsonElement>(
                Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<CancellationToken>())
            .Returns(JsonSerializer.Deserialize<JsonElement>(responseJson));

        await TagTools.TransferTag(_apiClient, tagId, email);

        await _apiClient.Received(1).PostAsync<JsonElement>(
            Arg.Is<string>(path => path.Contains(tagId) && path.StartsWith("v1/tags/")),
            Arg.Any<object?>(),
            Arg.Any<CancellationToken>());
    }
}
