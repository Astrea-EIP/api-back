using System.Reflection;

namespace proto_back.Shared;

/// <summary>
/// Version of the running api-back build, as returned by <c>GET /health</c>.
/// </summary>
/// <remarks>
/// The image build passes the Git tag (<c>vX.Y.Z</c>) as <c>InformationalVersion</c>
/// (Dockerfile build argument <c>APP_VERSION</c>, set by the publish workflow). A local
/// build without it reports <c>dev</c> (default in api-back.csproj).
/// </remarks>
public static class AppVersion
{
    /// <summary>The version of this build, for example <c>v0.11.0</c>, or <c>dev</c>.</summary>
    public static string Current { get; } = FromAssembly(typeof(AppVersion).Assembly);

    internal static string FromAssembly(Assembly assembly)
    {
        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        return Normalize(informational);
    }

    /// <summary>
    /// Drops the <c>+commit</c> suffix the SDK may append, and falls back to <c>dev</c>.
    /// </summary>
    internal static string Normalize(string? informationalVersion)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            return "dev";
        }

        var plus = informationalVersion.IndexOf('+');
        var version = plus >= 0 ? informationalVersion[..plus] : informationalVersion;
        return string.IsNullOrWhiteSpace(version) ? "dev" : version.Trim();
    }
}
