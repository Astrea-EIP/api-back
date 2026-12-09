using System.Net;
using System.Text.Json.Nodes;
using proto_back.Tests.Support;

namespace proto_back.Tests.Integration;

[Trait("Category", "Integration")]
public class HealthEndToEndTests
{
    [Fact]
    public async Task GetHealth_WithoutToken_Returns200WithStatusAndVersion()
    {
        using var ctx = ApiTestContext.Create();

        var response = await ctx.Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        Assert.Equal(new HashSet<string> { "status", "version" }, body.Select(kvp => kvp.Key).ToHashSet());
        Assert.Equal("ok", body["status"]!.GetValue<string>());
        Assert.Equal("dev", body["version"]!.GetValue<string>());
    }

    [Fact]
    public async Task GetHealth_InSwagger_HasNoSecurityRequirement()
    {
        using var ctx = ApiTestContext.Create();

        var doc = JsonNode.Parse(await ctx.Client.GetStringAsync("/swagger/v1/swagger.json"))!.AsObject();

        var operation = doc["paths"]!["/health"]!["get"]!.AsObject();
        Assert.Equal("getHealth", operation["operationId"]!.GetValue<string>());
        Assert.False(operation.ContainsKey("security"));
    }
}
