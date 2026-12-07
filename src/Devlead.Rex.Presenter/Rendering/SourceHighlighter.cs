using TextMateSharp.Grammars;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace Devlead.Rex.Presenter.Rendering;

/// <summary>
/// Highlights source files with TextMate grammars, picked by file extension, and renders them as Spectre text.
/// </summary>
public sealed class SourceHighlighter
{
    private static readonly string[] CommentMarkers = ["//", "#", "--", ";"];
    private static readonly char[] BreakAfter = [',', ';', '(', '|', '.', '/', '\\'];

    private readonly RegistryOptions options = new(ThemeName.DarkPlus);
    private readonly Registry registry;
    private readonly Theme theme;

    public SourceHighlighter()
    {
        registry = new Registry(options);
        theme = registry.GetTheme();
    }

    /// <summary>
    /// Highlights the file at <paramref name="path"/> in at most <paramref name="maxLines"/> rows, markers included.
    /// The preview starts at <paramref name="line"/>, counted from 1, else at the first line containing
    /// <paramref name="focus"/>, if one does. Lines wider than
    /// <paramref name="maxWidth"/> wrap at a word, continuing at their own indent, or under the text of a comment.
    /// </summary>
    public Paragraph Highlight(string path, int maxLines, int maxWidth, string? focus = null, int? line = null)
    {
        maxWidth = Math.Max(2, maxWidth);
        maxLines = Math.Max(1, maxLines);
        List<string> lines = [.. File.ReadLines(path).Select(Expand)];

        var first = (line, focus) switch
        {
            ({ } number, _) when number > 0 => Math.Min(number, Math.Max(1, lines.Count)) - 1,
            (_, { Length: > 0 } text) => Math.Max(0, lines.FindIndex(candidate => candidate.Contains(text, StringComparison.Ordinal))),
            _ => 0,
        };

        // Every line takes at least a row, so no more than maxLines lines can show.
        var shown = Prepare(path, lines, first, Math.Min(lines.Count, first + maxLines), maxWidth);

        // Markers for lines above and below take a row each, so a cut-off file doesn't look complete.
        var above = first;
        var room = Math.Max(1, maxLines - (above > 0 ? 1 : 0));
        var fitted = Fit(shown, room, lines.Count - first, maxWidth);
        var below = lines.Count - first - fitted.Count;

        var paragraph = new Paragraph();
        if (above > 0)
        {
            paragraph.Append($"… {above} {Lines(above)} above\n", new Style(Color.Grey));
        }

        for (var index = 0; index < fitted.Count; index++)
        {
            if (index > 0)
            {
                paragraph.Append("\n");
            }

            Append(paragraph, fitted[index]);
        }

        if (below > 0)
        {
            paragraph.Append($"\n… {below} more {Lines(below)}", new Style(Color.Grey));
        }

        return paragraph;

        static string Lines(int count) => count == 1 ? "line" : "lines";
    }

    /// <summary>
    /// Where a line's continuation rows start: at its indent, or after a leading comment marker and the spaces after
    /// it. At most half the width, so a deep indent still leaves room for text.
    /// </summary>
    /// <param name="line">The line, tabs expanded.</param>
    /// <param name="tokens">Its highlighting, which finds comment markers; null looks for common ones instead.</param>
    /// <param name="width">The pane's width.</param>
    internal static int Hang(string line, IToken[]? tokens, int width)
    {
        var indent = 0;
        while (indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        var markerEnd = -1;
        if (indent < line.Length)
        {
            if (tokens is not null)
            {
                var token = Array.Find(tokens, token => token.StartIndex <= indent && indent < token.EndIndex);
                if (token is not null && token.Scopes.Exists(scope => scope.StartsWith("punctuation.definition.comment", StringComparison.Ordinal)))
                {
                    markerEnd = Math.Min(token.EndIndex, line.Length);
                }
            }
            else if (Array.Find(CommentMarkers, marker => line.AsSpan(indent).StartsWith(marker, StringComparison.Ordinal)) is { } marker)
            {
                markerEnd = indent + marker.Length;
            }
        }

        var hang = indent;
        if (markerEnd > 0)
        {
            var text = markerEnd;
            while (text < line.Length && line[text] == ' ')
            {
                text++;
            }

            hang = text < line.Length ? text : indent;
        }

        return Math.Min(hang, width / 2);
    }

    /// <summary>
    /// Splits a line into rows of at most <paramref name="width"/> columns, continuation rows <paramref name="hang"/>
    /// narrower. Breaks at the last space that fits, then after punctuation, and only then mid-word. The spaces at a
    /// break are dropped.
    /// </summary>
    internal static List<(int Start, int End)> Wrap(string line, int width, int hang)
    {
        List<(int Start, int End)> rows = [];
        var start = 0;
        var available = width;

        while (line.Length - start > available)
        {
            // Text starts after the indent on the first row, so a break never leaves a row of only spaces.
            var text = start;
            while (rows.Count == 0 && text < line.Length && line[text] == ' ')
            {
                text++;
            }

            var limit = start + available;
            var end = text < limit ? line.LastIndexOf(' ', limit, limit - text + 1) : -1;
            if (end <= text)
            {
                end = text < limit ? line.LastIndexOfAny(BreakAfter, limit - 1, limit - text) + 1 : 0;
                if (end <= text)
                {
                    end = limit;
                }
            }

            rows.Add((start, end));

            start = end;
            while (start < line.Length && line[start] == ' ')
            {
                start++;
            }

            available = Math.Max(1, width - hang);
        }

        if (start < line.Length || rows.Count == 0)
        {
            rows.Add((start, line.Length));
        }

        return rows;
    }

    /// <summary>
    /// The whole lines that fit in <paramref name="room"/> rows, keeping a row for the marker below when some don't.
    /// A first line taller than the pane shows the rows that fit, so the pane is never empty.
    /// </summary>
    /// <param name="lines">The lines from the first one shown.</param>
    /// <param name="room">The rows for lines and the marker below.</param>
    /// <param name="remaining">How many lines the file has from the first one shown.</param>
    /// <param name="maxWidth">The pane's width.</param>
    private static List<SourceLine> Fit(List<SourceLine> lines, int room, int remaining, int maxWidth)
    {
        if (lines.Count == remaining && lines.Sum(line => line.Rows.Count) <= room)
        {
            return lines;
        }

        var budget = Math.Max(1, room - 1);
        List<SourceLine> fitted = [];
        var used = 0;
        foreach (var line in lines)
        {
            if (used + line.Rows.Count > budget)
            {
                break;
            }

            fitted.Add(line);
            used += line.Rows.Count;
        }

        if (fitted.Count == 0 && lines is [var tall, ..])
        {
            // Make room for the ellipsis that shows the line goes on.
            List<(int Start, int End)> rows = [.. tall.Rows.Take(budget)];
            var (start, end) = rows[^1];
            var width = (rows.Count == 1 ? 0 : tall.Hang) + end - start;
            rows[^1] = (start, width >= maxWidth && end - start > 1 ? end - 1 : end);
            fitted.Add(tall with { Rows = rows, Cut = true });
        }

        return fitted;
    }

    /// <summary>
    /// Tokenizes and wraps lines <paramref name="start"/> up to <paramref name="end"/>. Earlier lines are tokenized
    /// too, without being kept, so a preview that starts mid-file is highlighted the same as the whole file.
    /// </summary>
    private List<SourceLine> Prepare(string path, List<string> lines, int start, int end, int width)
    {
        var grammar = GetGrammar(Path.GetExtension(path));
        IStateStack? state = null;
        List<SourceLine> prepared = [];

        for (var index = grammar is null ? start : 0; index < end; index++)
        {
            var line = lines[index];
            var tokens = grammar?.TokenizeLine(line, state, TimeSpan.FromSeconds(1));
            state = tokens?.RuleStack;

            if (index >= start)
            {
                var hang = Hang(line, tokens?.Tokens, width);
                prepared.Add(new SourceLine(line, tokens?.Tokens, hang, Wrap(line, width, hang)));
            }
        }

        return prepared;
    }

    /// <summary>Appends a line's rows, each continuation after its hanging indent, highlighted when it has tokens.</summary>
    private void Append(Paragraph paragraph, SourceLine line)
    {
        for (var row = 0; row < line.Rows.Count; row++)
        {
            var (start, end) = line.Rows[row];
            if (row > 0)
            {
                paragraph.Append("\n" + new string(' ', line.Hang));
            }

            if (line.Tokens is null)
            {
                paragraph.Append(line.Text[start..end]);
                continue;
            }

            foreach (var token in line.Tokens)
            {
                var tokenStart = Math.Clamp(token.StartIndex, start, end);
                var tokenEnd = Math.Clamp(token.EndIndex, start, end);
                if (tokenEnd > tokenStart)
                {
                    paragraph.Append(line.Text[tokenStart..tokenEnd], GetStyle(token.Scopes));
                }
            }
        }

        if (line.Cut)
        {
            paragraph.Append("…", new Style(Color.Grey));
        }
    }

    private IGrammar? GetGrammar(string extension)
    {
        try
        {
            return options.GetScopeByExtension(extension) is { Length: > 0 } scope
                ? registry.LoadGrammar(scope)
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private Style GetStyle(List<string> scopes)
    {
        var foreground = -1;
        var fontStyle = FontStyle.NotSet;

        foreach (var rule in theme.Match(scopes))
        {
            if (foreground == -1 && rule.foreground > 0)
            {
                foreground = rule.foreground;
            }

            if (fontStyle == FontStyle.NotSet && rule.fontStyle > 0)
            {
                fontStyle = rule.fontStyle;
            }
        }

        var decoration = Decoration.None;
        if (fontStyle != FontStyle.NotSet && fontStyle.HasFlag(FontStyle.Bold))
        {
            decoration |= Decoration.Bold;
        }

        if (fontStyle != FontStyle.NotSet && fontStyle.HasFlag(FontStyle.Italic))
        {
            decoration |= Decoration.Italic;
        }

        return new Style(
            foreground: foreground > 0 ? ParseColor(theme.GetColor(foreground)) : null,
            decoration: decoration);
    }

    private static Color? ParseColor(string? hex)
    {
        if (hex is not { Length: >= 7 } || hex[0] != '#')
        {
            return null;
        }

        return new Color(
            Convert.ToByte(hex[1..3], 16),
            Convert.ToByte(hex[3..5], 16),
            Convert.ToByte(hex[5..7], 16));
    }

    private static string Expand(string line) => line.Replace("\t", "    ");

    /// <param name="Text">The line, tabs expanded.</param>
    /// <param name="Tokens">Its highlighting, or null without a grammar.</param>
    /// <param name="Hang">Where its continuation rows start.</param>
    /// <param name="Rows">Its rows, as ranges of <paramref name="Text"/>.</param>
    /// <param name="Cut">Whether rows that didn't fit the pane were left out.</param>
    private sealed record SourceLine(string Text, IToken[]? Tokens, int Hang, List<(int Start, int End)> Rows, bool Cut = false);
}
