using System.Collections.Concurrent;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// A temporary directory with a tour config, its source files, and the saved sessions. Deleted on dispose.
/// </summary>
public sealed class TestDirectory : IDisposable
{
    public const string Config = """
        title: Tour
        items:
          - title: Hello
            description: Says hello.
            command: dotnet
            args: [run, hello.cs]
            source: hello.cs
            focus: Hello
          - title: CI
            description: The build pipeline.
            source: ci.yml
          - title: More
            items:
              - title: Nested
                command: echo
                args: [nested, "with space"]
                env:
                  GREETING: hi
                workingDirectory: sub
        """;

    public const string HelloSource = """
        // A file-based app.
        using System;

        Console.WriteLine("Hello Cake");
        """;

    private static readonly ConcurrentDictionary<string, byte> ActivePaths = new();

    public TestDirectory()
    {
        Path = Directory.CreateTempSubdirectory("rp-tests-").FullName;
        ActivePaths[Path] = 0;
        File.WriteAllText(ConfigPath, Config);
        File.WriteAllText(System.IO.Path.Combine(Path, "hello.cs"), HelloSource);
        File.WriteAllText(System.IO.Path.Combine(Path, "ci.yml"), "on: push\n");
    }

    /// <summary>The directories in use, which snapshots show as {Directory}.</summary>
    public static IEnumerable<string> Active => ActivePaths.Keys;

    public string Path { get; }

    public string ConfigPath => System.IO.Path.Combine(Path, "rp.yaml");

    public string ResumePath => System.IO.Path.Combine(Path, "resume");

    public string Write(string name, string content)
    {
        var path = System.IO.Path.Combine(Path, name);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        ActivePaths.TryRemove(Path, out _);

        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Left for the system to clean up.
        }
    }
}
