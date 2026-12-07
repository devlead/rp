// Exits with the code it's given, so rp shows what a failing command looks like.

var code = args is [var first, ..] && int.TryParse(first, out var parsed) ? parsed : 1;

Console.WriteLine($"Exiting with {code}.");
Console.Error.WriteLine("Anything on standard error shows in the Output pane too.");

// rp shows the exit code under the output, and a non-zero one turns Rex's status for this pane to an error.
return code;
