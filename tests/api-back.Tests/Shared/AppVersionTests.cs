using proto_back.Shared;

namespace proto_back.Tests.Shared;

[Trait("Category", "Unit")]
public class AppVersionTests
{
    [Theory]
    [InlineData("v0.11.0", "v0.11.0")]
    [InlineData("v0.11.0+3f2a1bc", "v0.11.0")]
    [InlineData(" v1.2.3 ", "v1.2.3")]
    [InlineData("dev", "dev")]
    [InlineData(null, "dev")]
    [InlineData("", "dev")]
    [InlineData("+3f2a1bc", "dev")]
    public void Normalize_ReturnsTheVersionWithoutCommitSuffix(string? informational, string expected)
    {
        Assert.Equal(expected, AppVersion.Normalize(informational));
    }

    [Fact]
    public void Current_LocalBuild_IsDev()
    {
        // Tests build api-back without the APP_VERSION build argument.
        Assert.Equal("dev", AppVersion.Current);
    }
}
