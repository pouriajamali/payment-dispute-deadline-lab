// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

using System.Text.Json;
using DisputeLab;

internal static class PortfolioChecks
{
    public static int Run(string folder)
    {
        var input = JsonSerializer.Deserialize<PortfolioFile>(File.ReadAllText(Path.Combine(folder, "portfolio.json")), LabJson.Options)!;
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "portfolio.expected.json")));
        var checks = 0;
        void Check(string label, bool passed)
        {
            if (!passed)
                throw new Exception($"Portfolio check failed: {label}");
            Console.WriteLine($"PASS portfolio {label}");
            checks++;
        }
        PortfolioSnapshot At(DateTimeOffset time, PortfolioFile? file = null) =>
            new PortfolioReplay(new FixedClock(time)).Run(file ?? input);
        static string Json<T>(T value) => JsonSerializer.Serialize(value, LabJson.Options);
        static PortfolioCaseState Case(PortfolioSnapshot value, string id) =>
            value.Cases.Single(entry => entry.State.CaseId == id);
        void Reject(string name, PortfolioFile file)
        {
            try { At(input.Cases[0].Contract.Deadline.AddSeconds(6), file); }
            catch (InvalidDataException) { Check(name, true); return; }
            Check(name, false);
        }

        foreach (var entry in expected.RootElement.EnumerateArray())
        {
            var time = entry.GetProperty("asOf").GetDateTimeOffset();
            var snapshot = At(time);
            var queue = snapshot.Queue.Select(item => $"{item.CaseId}/{Json(item.Action).Trim('"')}");
            var states = snapshot.Cases.Select(item => new
            {
                defense = item.State.DefenseWindow,
                confirmation = item.State.Confirmation,
                closed = item.Closure is not null
            });
            Check($"{time:HH:mm:ss} order and ranks", JsonElement.DeepEquals(entry.GetProperty("queue"),
                JsonSerializer.SerializeToElement(queue, LabJson.Options)) &&
                snapshot.Queue.Select(item => item.Rank).SequenceEqual(Enumerable.Range(1, snapshot.Queue.Length)));
            Check($"{time:HH:mm:ss} case states", JsonElement.DeepEquals(entry.GetProperty("cases"),
                JsonSerializer.SerializeToElement(states, LabJson.Options)));
        }

        var cutoff = input.Cases[0].Contract.Deadline;
        var afterReceipt = cutoff.AddSeconds(4);
        var afterRetry = cutoff.AddSeconds(5);
        var sample = At(afterRetry);
        var random = new Random(42);
        for (int trial = 0; trial < 24; trial++)
        {
            var reordered = input.Cases.Select(item =>
            {
                var events = item.Events.ToArray();
                random.Shuffle(events);
                return item with { Events = events };
            }).ToArray();
            random.Shuffle(reordered);
            Check($"deterministic permutation {trial + 1}", Json(At(afterRetry, new(reordered))) == Json(sample));
        }

        var missingAReceipt = new PortfolioFile(input.Cases.Select(item => item.Contract.CaseId == "CASE-A"
            ? item with { Events = item.Events.Where(evt => evt.Kind != EventKind.SubmissionReceipt).ToArray() }
            : item).ToArray());
        var counterfactual = At(afterReceipt, missingAReceipt);
        var actual = At(afterReceipt);
        Check("late receipt changes its own case", Case(actual, "CASE-A").State.DefenseWindow == DefenseWindow.SubmittedOnTime &&
            Case(counterfactual, "CASE-A").State.DefenseWindow == DefenseWindow.NeedsReview);
        Check("late receipt leaves every other case byte-equivalent at the same instant",
            Json(actual.Cases.Where(item => item.State.CaseId != "CASE-A")) ==
            Json(counterfactual.Cases.Where(item => item.State.CaseId != "CASE-A")));
        Check("currencies and shared event IDs remain case-local",
            sample.Cases.Select(item => (item.State.Currency, item.State.NetMinor))
                .SequenceEqual(new[] { ("EUR", -12900L), ("USD", -4500L), ("JPY", -16000L), ("GBP", 0L) }) &&
            sample.Cases.Take(2).All(item => item.State.Timeline.Any(evt => evt.EventId == "receipt" && !evt.Duplicate)));
        Check("duplicate leaves the global queue and net unchanged",
            Json(actual.Queue) == Json(sample.Queue) &&
            Case(sample, "CASE-C").State.NetMinor == Case(actual, "CASE-C").State.NetMinor &&
            Case(sample, "CASE-C").State.Timeline.Count(evt => evt.Duplicate) == 1);
        var closed = At(cutoff.AddSeconds(6));
        Check("closure removes both tasks and retains the financial evidence",
            Case(closed, "CASE-C").Closure?.EvidenceRef == "closure/CASE-C" &&
            Case(closed, "CASE-C").State.Queue.Count == 0 &&
            Case(closed, "CASE-C").State.Financial == FinancialOutcome.SecondChargeback &&
            Case(closed, "CASE-C").State.NetMinor == -16000 && closed.Queue.All(work => work.CaseId != "CASE-C"));
        Check("closure does not renumber surviving work IDs",
            sample.Queue.Where(work => work.CaseId != "CASE-C").Select(work => work.WorkId)
                .SequenceEqual(closed.Queue.Select(work => work.WorkId)));
        Check("same deadline competing actions remain distinct",
            sample.Queue.Where(work => work.CaseId == "CASE-C").Select(work => work.Action)
                .SequenceEqual(new[] { OperationsAction.ReconcileSecondChargeback, OperationsAction.ReviewSubmissionEvidence }));

        var first = input.Cases[0];
        var retry = first.Events.Last();
        Reject("reject empty portfolio", new([]));
        Reject("reject repeated global case ID across currencies", new([.. input.Cases,
            first with { Contract = first.Contract with { Currency = "EUR" } }]));
        Reject("reject conflicting visible payload in the same case scope",
            new([first with { Events = [.. first.Events, retry with { AmountMinor = 1 }] }]));
        Reject("reject closure received before occurrence",
            new([first with { Closure = first.Closure! with { ReceivedAt = cutoff } }]));
        Reject("reject invalid case currency",
            new([first with { Contract = first.Contract with { Currency = "eu" } }]));
        return checks;
    }
}
