namespace Devlead.Rex.Presenter.Resume;

/// <summary>
/// Builds the command line that starts this app again, for the side panes and for Rex to resume them.
/// </summary>
public static class SelfCommand
{
    public static IReadOnlyList<string> Get(params ReadOnlySpan<string> args)
    {
        var processPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Unable to resolve the current process path.");

        var isDotnetHost = Path.GetFileNameWithoutExtension(processPath)
            .Equals("dotnet", StringComparison.OrdinalIgnoreCase);

        // Under the dotnet host the first argument is the app's .dll. Unlike Assembly.Location, it also works in
        // single-file builds, which never run under the dotnet host.
        return isDotnetHost
            ? [processPath, Environment.GetCommandLineArgs()[0], .. args]
            : [processPath, .. args];
    }
}
