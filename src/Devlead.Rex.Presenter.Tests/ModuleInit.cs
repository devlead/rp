using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

/// <summary>
/// Keeps every snapshot under Snapshots/{framework}/{type}/{method}/, and hides what changes between runs and machines.
/// </summary>
internal static partial class ModuleInit
{
    private const string TargetFrameworkMoniker = "net11.0";

    [ModuleInitializer]
    public static void Initialize()
    {
        Verifier.DerivePathInfo((_, projectDirectory, type, method) => new PathInfo(
            directory: Path.Combine(projectDirectory, "Snapshots", TargetFrameworkMoniker, type.Name, method.Name),
            typeName: "_",
            methodName: "_"));

        // The panes start this test host again, as they start the app, so its path ends up in commands.
        string[] self = [.. new[] { Environment.ProcessPath, Environment.GetCommandLineArgs()[0] }.OfType<string>()];

        VerifierSettings.AddScrubber(builder =>
        {
            foreach (var path in self)
            {
                ReplacePath(builder, path, "{Self}");
            }

            foreach (var path in TestDirectory.Active)
            {
                ReplacePath(builder, path, "{Directory}");
            }

            // A new session's id and each call's idempotency key are random.
            var text = builder.ToString();
            var scrubbed = SessionId().Replace(IdempotencyKey().Replace(text, "\"idempotency_key\":\"{key}\""), "{SessionId}");
            if (scrubbed != text)
            {
                builder.Clear().Append(scrubbed);
            }
        });
    }

    /// <summary>Replaces <paramref name="path"/> as written and as JSON escapes it, with / after it on every OS.</summary>
    private static void ReplacePath(StringBuilder builder, string path, string name)
    {
        var escaped = path.Replace("\\", "\\\\", StringComparison.Ordinal);
        builder
            .Replace(escaped + "\\\\", name + "/")
            .Replace(path + Path.DirectorySeparatorChar, name + "/")
            .Replace(escaped, name)
            .Replace(path, name);
    }

    [GeneratedRegex(@"""idempotency_key"":""[0-9a-f-]{36}""")]
    private static partial Regex IdempotencyKey();

    [GeneratedRegex(@"\b[0-9a-f]{32}\b")]
    private static partial Regex SessionId();
}
