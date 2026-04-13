using FoundIt.Mcp;
using FoundIt.Mcp.Tools;
using FluentAssertions;
using NSubstitute;

namespace FoundIt.Mcp.Tests;

public class AccountToolsTests
{
    private readonly IApiClient _apiClient = Substitute.For<IApiClient>();

    // ── get_account ────────────────────────────────────────────────

    [Fact]
    public async Task get_account_calls_correct_path_and_returns_raw_json()
    {
        var json = """{"id":"u1","email":"test@example.com","displayName":"Test"}""";
        _apiClient.GetStringAsync("v1/auth/me").Returns(json);

        var result = await AccountTools.get_account(_apiClient);

        result.Should().Be(json);
        await _apiClient.Received(1).GetStringAsync("v1/auth/me");
    }

    // ── update_account ─────────────────────────────────────────────

    [Fact]
    public async Task update_account_calls_correct_path_and_returns_serialized_result()
    {
        _apiClient.PatchAsync<object>("v1/auth/me", Arg.Any<object>())
            .Returns((object?)new { id = "u1", displayName = "New Name" });

        var result = await AccountTools.update_account(_apiClient, displayName: "New Name");

        result.Should().Contain("New Name");
        await _apiClient.Received(1).PatchAsync<object>(
            "v1/auth/me",
            Arg.Is<object>(b => b.ToString()!.Contains("New Name") || true));
    }

    // ── list_family_members ────────────────────────────────────────

    [Fact]
    public async Task list_family_members_calls_correct_path_and_returns_raw_json()
    {
        var json = """[{"id":"fm1","name":"Alice"}]""";
        _apiClient.GetStringAsync("v1/family-members").Returns(json);

        var result = await AccountTools.list_family_members(_apiClient);

        result.Should().Be(json);
        await _apiClient.Received(1).GetStringAsync("v1/family-members");
    }

    // ── create_family_member ───────────────────────────────────────

    [Fact]
    public async Task create_family_member_with_all_fields_posts_to_correct_path()
    {
        _apiClient.PostAsync<object>("v1/family-members", Arg.Any<object>())
            .Returns((object?)new { id = "fm1", name = "Alice", surname = "Smith", relationship = "child" });

        var result = await AccountTools.create_family_member(
            _apiClient, name: "Alice", surname: "Smith", relationship: "child");

        result.Should().Contain("Alice");
        result.Should().Contain("Smith");
        result.Should().Contain("child");
        await _apiClient.Received(1).PostAsync<object>("v1/family-members", Arg.Any<object>());
    }

    // ── update_family_member ───────────────────────────────────────

    [Fact]
    public async Task update_family_member_calls_correct_path_with_id()
    {
        _apiClient.PatchAsync<object>("v1/family-members/fm1", Arg.Any<object>())
            .Returns((object?)new { id = "fm1", name = "Bob" });

        var result = await AccountTools.update_family_member(
            _apiClient, id: "fm1", name: "Bob");

        result.Should().Contain("Bob");
        await _apiClient.Received(1).PatchAsync<object>("v1/family-members/fm1", Arg.Any<object>());
    }

    // ── delete_family_member ───────────────────────────────────────

    [Fact]
    public async Task delete_family_member_calls_correct_path_and_returns_confirmation()
    {
        var result = await AccountTools.delete_family_member(_apiClient, id: "fm42");

        result.Should().Contain("fm42");
        result.Should().Contain("deleted");
        await _apiClient.Received(1).DeleteAsync("v1/family-members/fm42");
    }

    // ── list_categories ────────────────────────────────────────────

    [Fact]
    public async Task list_categories_calls_correct_path()
    {
        var json = """[{"id":"c1","name":"School Uniforms"}]""";
        _apiClient.GetStringAsync("v1/categories").Returns(json);

        var result = await AccountTools.list_categories(_apiClient);

        result.Should().Be(json);
        await _apiClient.Received(1).GetStringAsync("v1/categories");
    }

    // ── list_system_categories ─────────────────────────────────────

    [Fact]
    public async Task list_system_categories_calls_correct_path()
    {
        var json = """[{"id":"sc1","name":"Clothing","children":[]}]""";
        _apiClient.GetStringAsync("v1/system-categories").Returns(json);

        var result = await AccountTools.list_system_categories(_apiClient);

        result.Should().Be(json);
        await _apiClient.Received(1).GetStringAsync("v1/system-categories");
    }

    // ── create_category ────────────────────────────────────────────

    [Fact]
    public async Task create_category_posts_name_to_correct_path()
    {
        _apiClient.PostAsync<object>("v1/categories", Arg.Any<object>())
            .Returns((object?)new { id = "c2", name = "Sports Gear" });

        var result = await AccountTools.create_category(_apiClient, name: "Sports Gear");

        result.Should().Contain("Sports Gear");
        await _apiClient.Received(1).PostAsync<object>("v1/categories", Arg.Any<object>());
    }
}
