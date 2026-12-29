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

    /// <summary>
    /// Replaces the tour with one whose sources Rex shows: a picture, a table, folders and a binary file, beside code.
    /// </summary>
    public void WriteViewTour()
    {
        File.WriteAllText(ConfigPath, """
            title: Views
            items:
              - title: Picture
                source: picture.png
              - title: Table
                source: data.csv
                view: table
              - title: Docs
                source: docs
              - title: More docs
                source: more
              - title: Code
                command: dotnet
                args: [run, hello.cs]
                source: hello.cs
              - title: Data
                source: data.csv
              - title: Data as source
                source: data.csv
                view: source
              - title: Blob
                source: blob
              - title: Code as hex
                source: hello.cs
                view: hex
              - title: Docs listing
                source: docs
                view: folder
            """);

        // A PNG's signature and the start of its header, NUL bytes included.
        File.WriteAllBytes(System.IO.Path.Combine(Path, "picture.png"), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D]);
        File.WriteAllBytes(System.IO.Path.Combine(Path, "blob"), [1, 2, 0, 3]);
        Write("data.csv", "name,size\nrp,1\n");
        Directory.CreateDirectory(System.IO.Path.Combine(Path, "docs"));
        Write(System.IO.Path.Combine("docs", "readme.md"), "# Docs\n");
        Directory.CreateDirectory(System.IO.Path.Combine(Path, "more"));
    }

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
