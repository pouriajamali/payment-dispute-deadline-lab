// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

using System.Text.Json;
using DisputeLab;

if (args.Length is not (2 or 4) || args[0] != "replay" ||
    (args.Length == 4 && args[2] != "--html"))
{
    Console.Error.WriteLine("Usage: DisputeLab replay CASE.json [--html PATH]");
    return 2;
}

try
{
    var file = JsonSerializer.Deserialize<CaseFile>(File.ReadAllText(args[1]), LabJson.Options)
        ?? throw new InvalidDataException("A case file is required.");
    var state = new Replay(TimeProvider.System).Run(file);
    var json = JsonSerializer.Serialize(state, LabJson.Options);
    if (args.Length == 4)
    {
        using var template = new StreamReader(typeof(Replay).Assembly.GetManifestResourceStream("demo.html")!);
        File.WriteAllText(args[3], template.ReadToEnd().Replace("{{RESULT_JSON}}", json, StringComparison.Ordinal));
    }
    Console.WriteLine(json);
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or InvalidDataException or OverflowException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
