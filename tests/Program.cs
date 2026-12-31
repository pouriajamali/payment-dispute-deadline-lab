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
using var snapshots = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "replay.expected.json")));
foreach (var item in snapshots.RootElement.EnumerateArray())
{
    var asOf = item.GetProperty("asOf").GetDateTimeOffset();
    var snapshot = At(asOf);
    var actual = JsonSerializer.SerializeToElement(snapshot, LabJson.Options);
    var stamp = asOf.ToString("HH:mm:ss");
    foreach (var field in new[] { "defenseWindow", "confirmation", "operations", "financial" })
        Equal($"{stamp} {field}", item.GetProperty(field).GetString(), actual.GetProperty(field).GetString());
    Equal($"{stamp} netMinor", item.GetProperty("netMinor").GetInt64(), snapshot.NetMinor);
    Equal($"{stamp} duplicate deliveries", item.GetProperty("duplicates").GetInt32(), snapshot.Timeline.Count(delivery => delivery.Duplicate));
    var reference = item.GetProperty("evidenceRef").GetString();
    if (reference is null)
        Equal($"{stamp} no queue item", 0, snapshot.Queue.Count);
    else
        Equal($"{stamp} queue evidence", true, snapshot.Queue.Single().EvidenceRefs.Contains(reference));
}
Equal("same queue on redelivery", JsonSerializer.Serialize(At(close.AddMinutes(14)).Queue, LabJson.Options),
    JsonSerializer.Serialize(At(close.AddMinutes(15)).Queue, LabJson.Options));

CaseFile WithSubmission(DateTimeOffset issuedAt, DateTimeOffset receivedAt) => input with
{
    Events = input.Events.Select(item => item.Kind == EventKind.SubmissionReceipt
        ? item with { OccurredAt = issuedAt, ReceivedAt = receivedAt } : item).ToArray()
};

var oneSecondBefore = close.AddSeconds(-1);
var oneSecondAfter = close.AddSeconds(1);
Equal("receipt one second before", DefenseWindow.SubmittedOnTime, At(final, WithSubmission(oneSecondBefore, oneSecondBefore)).DefenseWindow);
Equal("receipt one second after", DefenseWindow.SubmittedLate, At(final, WithSubmission(oneSecondAfter, oneSecondAfter)).DefenseWindow);
var delayedReceipt = WithSubmission(oneSecondBefore, close.AddSeconds(2));
Equal("late delivery hides timely evidence", DefenseWindow.NeedsReview, At(oneSecondAfter, delayedReceipt).DefenseWindow);
Equal("timely evidence classified once visible", DefenseWindow.SubmittedOnTime, At(close.AddSeconds(2), delayedReceipt).DefenseWindow);
var noProof = input with { Events = input.Events.Where(item => item.Kind != EventKind.SubmissionReceipt).ToArray() };
var unresolved = At(final, noProof);
Equal("financial action does not hide unresolved evidence", OperationsAction.ReviewSubmissionEvidence,
    unresolved.Queue[1].Action);
Equal("missing receipt queue references contract", true,
    unresolved.Queue[1].EvidenceRefs.Contains(input.Contract.DeadlineSource));
T ReadChecklist<T>(string filename) =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder, "checklist", filename)), LabJson.Options)!;
var checklistInput = ReadChecklist<ChecklistInput>("input.json");
var gold = ReadChecklist<ChecklistGold>("gold.json");
var candidate = ReadChecklist<ChecklistCandidate>("candidate.json");
var report = Checklist.Compare(checklistInput, gold, candidate);
using var checklistExpected = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "checklist", "expected.json")));
var reportResult = JsonSerializer.SerializeToElement(report, LabJson.Options);
foreach (var field in checklistExpected.RootElement.EnumerateObject())
{
    var actual = reportResult.GetProperty(field.Name);
    if (!JsonElement.DeepEquals(field.Value, actual))
        throw new Exception($"Checklist {field.Name}: expected {field.Value}, got {actual}");
    Console.WriteLine($"PASS checklist {field.Name}: expected={field.Value}, actual={actual}");
    checks++;
}
var badCandidate = candidate.Cases[0] with
{
    Requested = ["delivery_confirmation", "customer_communication"],
    Claims = [new EvidenceClaim("delivery_confirmation", "goods-label"), new EvidenceClaim("delivery_confirmation", "goods-label"),
        new EvidenceClaim("customer_communication", "goods-email"), new EvidenceClaim("order_record", "missing-doc")]
};
var badScore = Checklist.Compare(checklistInput, gold, candidate with { Cases = [badCandidate, .. candidate.Cases.Skip(1)] })
    .CapturedCandidate;
Equal("checklist missing requirement scored separately", 1, badScore.MissingRequirements);
Equal("checklist omitted witness scored separately", 1, badScore.OmittedAvailableEvidence);
Equal("bad and unknown witnesses counted once", 2, badScore.UnsupportedClaims);
Reject<InvalidDataException>("missing candidate case", () =>
    Checklist.Compare(checklistInput, gold, candidate with { Cases = candidate.Cases.Skip(1).ToArray() }));
Reject<InvalidDataException>("duplicate candidate case", () =>
    Checklist.Compare(checklistInput, gold, candidate with { Cases = [.. candidate.Cases, candidate.Cases[0]] }));
checks += PortfolioChecks.Run(folder);
Console.WriteLine($"{checks} checks passed.");
