// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

using System.Text.Json;
using DisputeLab;

try
{
    if (args.Length == 4 && args[0] == "checklist")
    {
        var report = Checklist.Compare(Read<ChecklistInput>(args[1]), Read<ChecklistGold>(args[2]),
            Read<ChecklistCandidate>(args[3]));
        Console.WriteLine(JsonSerializer.Serialize(report, LabJson.Options));
        return 0;
    }

    if (args.Length < 2 || args[0] != "replay")
        throw new ArgumentException("Usage: DisputeLab replay CASE.json [--as-of UTC] [--html PATH] [--walkthrough]\n       DisputeLab checklist INPUT.json GOLD.json CANDIDATE.json");

    var options = ParseOptions(args.AsSpan(2));
    var file = Read<CaseFile>(args[1]);
    var observedAt = options.AsOf ?? TimeProvider.System.GetUtcNow();
    var state = new Replay(new FixedClock(observedAt)).Run(file);
    var json = options.Walkthrough
        ? JsonSerializer.Serialize(new Walkthrough(state, BuildSnapshots(file, observedAt)), LabJson.Options)
        : JsonSerializer.Serialize(state, LabJson.Options);
    if (options.Html is { } html)
    {
        if (Path.GetFullPath(html).Equals(Path.GetFullPath(args[1]), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a distinct path for HTML output.");
        using var template = new StreamReader(typeof(Replay).Assembly.GetManifestResourceStream("demo.html")!);
        File.WriteAllText(html, template.ReadToEnd().Replace("{{RESULT_JSON}}", json, StringComparison.Ordinal));
    }
    Console.WriteLine(json);
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or InvalidDataException or OverflowException
    or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static T Read<T>(string path) where T : class =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(path), LabJson.Options)
    ?? throw new InvalidDataException($"Expected a JSON object in {path}.");

static CaseState[] BuildSnapshots(CaseFile file, DateTimeOffset observedAt)
{
    var snapshotTimes = file.Events.Select(item => item.ReceivedAt)
        .Append(file.Contract.Deadline).Append(observedAt);
    return snapshotTimes.Where(time => time <= observedAt).Distinct().Order()
        .Select(time => new Replay(new FixedClock(time)).Run(file)).ToArray();
}

static (DateTimeOffset? AsOf, string? Html, bool Walkthrough) ParseOptions(ReadOnlySpan<string> args)
{
    DateTimeOffset? asOf = null;
    string? html = null;
    var walkthrough = false;
    for (int index = 0; index < args.Length; index++)
    {
        switch (args[index])
        {
            case "--as-of" when asOf is null && index + 1 < args.Length:
                asOf = JsonSerializer.Deserialize<DateTimeOffset>(JsonSerializer.Serialize(args[++index]), LabJson.Options);
                break;
            case "--html" when html is null && index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal):
                html = args[++index];
                break;
            case "--walkthrough" when !walkthrough:
                walkthrough = true;
                break;
            default:
                throw new ArgumentException($"Invalid or repeated argument: {args[index]}");
        }
    }
    return (asOf, html, walkthrough);
}
