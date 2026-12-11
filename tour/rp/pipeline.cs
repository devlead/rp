#:sdk Cake.Sdk@7.1.0
#:package Microsoft.Bcl.Cryptography@11.0.1
#:project ../../src/Devlead.Rex.Presenter.Cake/Devlead.Rex.Presenter.Cake.csproj

// A Cake build that rp follows with no code: rp.Cake's module tells rp about Setup, each task as it starts, and
// Teardown. Your own build references the package: #:package rp.Cake@<version>. Outside rp, it's just a build.

Setup(context => Information("Setting up."));

Task("Clean")
    .Does(() => Pause("Cleaning"));

Task("Restore")
    .IsDependentOn("Clean")
    .Does(() => Pause("Restoring"));

Task("Build")
    .IsDependentOn("Restore")
    .Does(() =>
    {
        Pause("Compiling");

        // A step finer than a task, with the RpFocus alias.
        RpFocus("Pause(\"Linking\")");
        Pause("Linking");
    });

Teardown(context => Information("Done."));

RunTarget(Argument("target", "Build"));

static void Pause(string step)
{
    Console.WriteLine($"{step}…");
    Thread.Sleep(TimeSpan.FromSeconds(2));
}
