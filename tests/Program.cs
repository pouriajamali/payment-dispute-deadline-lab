// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

using System.Text.Json;
using DisputeLab;

var folder = args.Length == 1 ? args[0] : "fixtures";
var input = JsonSerializer.Deserialize<CaseFile>(File.ReadAllText(Path.Combine(folder, "reference.json")), LabJson.Options)!;
using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "reference.expected.json")));
var close = input.Contract.Deadline;
var final = close.AddHours(1);
CaseState At(DateTimeOffset time, CaseFile? file = null) => new Replay(new FixedClock(time)).Run(file ?? input);
var checks = 0;
void Equal<T>(string name, T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{name}: expected {expected}, got {actual}");
    Console.WriteLine($"PASS {name}: expected={expected}, actual={actual}");
    checks++;
}
void Reject<T>(string name, Action action) where T : Exception
{
    try { action(); }
    catch (T) { Equal(name, typeof(T).Name, typeof(T).Name); return; }
    throw new Exception($"{name}: expected {typeof(T).Name}");
}

var state = At(final);
var json = JsonSerializer.SerializeToElement(state, LabJson.Options);
foreach (var property in expected.RootElement.EnumerateObject())
{
    var actual = property.Name == "duplicateEventIds"
        ? JsonSerializer.SerializeToElement(state.Timeline.Where(item => item.Duplicate).Select(item => item.EventId))
        : json.GetProperty(property.Name);
    if (!JsonElement.DeepEquals(property.Value, actual))
        throw new Exception($"{property.Name}: expected {property.Value}, got {actual}");
    Console.WriteLine($"PASS {property.Name}: expected={property.Value}, actual={actual}");
    checks++;
}
Equal("reversal is provisional", FinancialOutcome.ReversalProvisional, At(close.AddMinutes(14)).Financial);
Equal("duplicate has no financial effect", 0L, At(close.AddMinutes(15)).NetMinor);
Equal("duplicate preserves action", At(close.AddMinutes(14)).Operations, At(close.AddMinutes(15)).Operations);
Equal("exact cutoff is inclusive", DefenseWindow.SubmittedOnTime,
    At(final, input with { Events = input.Events.Select(item => item.Kind == EventKind.SubmissionReceipt
        ? item with { OccurredAt = close, ReceivedAt = close } : item).ToArray() }).DefenseWindow);
Equal("missing proof needs review", DefenseWindow.NeedsReview,
    At(final, input with { Events = input.Events.Where(item => item.Kind != EventKind.SubmissionReceipt).ToArray() }).DefenseWindow);
Equal("untrusted proof needs review", DefenseWindow.NeedsReview,
    At(final, input with { Contract = input.Contract with { TrustedReceiptRef = "different-receipt" } }).DefenseWindow);
Equal("input order independent", true, JsonSerializer.Serialize(state, LabJson.Options) ==
    JsonSerializer.Serialize(At(final, input with { Events = input.Events.Reverse().ToArray() }), LabJson.Options));
var retry = input.Events.Last(item => item.EventId == "evt-reversal");
Reject<InvalidDataException>("conflicting retry payload", () =>
    At(final, input with { Events = [.. input.Events, retry with { ReceivedAt = final, AmountMinor = 1 }] }));
Reject<JsonException>("offset omitted", () =>
    JsonSerializer.Deserialize<CaseFile>(File.ReadAllText(Path.Combine(folder, "reference.json")).Replace("Z\"", "\""), LabJson.Options));
Reject<InvalidDataException>("negative amount", () =>
    At(final, input with { Events = [.. input.Events, retry with { EventId = "bad", AmountMinor = -1 }] }));
Console.WriteLine($"{checks} checks passed.");
