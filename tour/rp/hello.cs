// Shows what rp hands a command: its arguments, working directory and environment.

// rp runs commands without a shell, so each argument arrives exactly as written in rp.yaml.
Console.WriteLine($"Arguments ({args.Length}):");
foreach (var arg in args)
{
    Console.WriteLine($"  [{arg}]");
}

// workingDirectory in rp.yaml, or the config's folder when it's not set.
Console.WriteLine($"Working directory: {Environment.CurrentDirectory}");

// env in rp.yaml adds variables on top of rp's own environment.
foreach (var name in new[] { "TOUR_GREETING", "TOUR_STEP" })
{
    Console.WriteLine($"{name}: {Environment.GetEnvironmentVariable(name) ?? "(not set)"}");
}
