// A .NET file-based app: run it with `dotnet run hello.cs`.
using System.Runtime.InteropServices;

Console.WriteLine($"Hello from C# {Environment.Version}");
Console.WriteLine($"OS       : {RuntimeInformation.OSDescription}");
Console.WriteLine($"Arch     : {RuntimeInformation.OSArchitecture}");
Console.WriteLine($"Directory: {Environment.CurrentDirectory}");

foreach (var (name, value) in new[] { ("REX_BLOCK", "REX_BLOCK"), ("User", "USERNAME") })
{
    Console.WriteLine($"{name,-9}: {Environment.GetEnvironmentVariable(value) ?? "<not set>"}");
}
