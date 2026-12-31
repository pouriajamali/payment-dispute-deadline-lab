// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

namespace DisputeLab;

public sealed record CaseClosure(DateTimeOffset OccurredAt, DateTimeOffset ReceivedAt, string EvidenceRef);
public sealed record PortfolioCase(CaseContract Contract, DisputeEvent[] Events, CaseClosure? Closure = null);
public sealed record PortfolioFile(PortfolioCase[] Cases);

public sealed record PortfolioCaseState(CaseState State, CaseClosure? Closure);
public sealed record RankedWork(int Rank, string CaseId, DateTimeOffset Deadline, string Currency,
    string WorkId, OperationsAction Action, string[] EvidenceRefs);
public sealed record PortfolioSnapshot(DateTimeOffset ObservedAt, PortfolioCaseState[] Cases, RankedWork[] Queue);

public sealed class PortfolioReplay(TimeProvider clock)
{
    public PortfolioSnapshot Run(PortfolioFile file)
    {
        if (file.Cases.Length == 0)
            throw new InvalidDataException("Provide at least one portfolio case.");

        var observedAt = clock.GetUtcNow();
        var replay = new Replay(new FixedClock(observedAt));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var cases = new List<PortfolioCaseState>();
        foreach (var item in file.Cases)
        {
            if (item is null || !seen.Add(item.Contract.CaseId))
                throw new InvalidDataException("Portfolio entries must be non-null and have unique case IDs.");
            if (item.Closure is { } closure &&
                (closure.OccurredAt.Offset != TimeSpan.Zero || closure.ReceivedAt.Offset != TimeSpan.Zero ||
                 closure.ReceivedAt < closure.OccurredAt || string.IsNullOrWhiteSpace(closure.EvidenceRef)))
                throw new InvalidDataException($"Case {item.Contract.CaseId} has invalid closure evidence or UTC times.");

            var state = replay.Run(new CaseFile(item.Contract, item.Events));
            var observedClosure = item.Closure is { } record && record.ReceivedAt <= observedAt ? record : null;
            if (observedClosure is not null)
                state = state with { Queue = [], Operations = OperationsAction.None };
            cases.Add(new(state, observedClosure));
        }

        var orderedCases = cases.OrderBy(item => item.State.CaseId, StringComparer.Ordinal).ToArray();
        var queue = orderedCases.SelectMany(item => item.State.Queue.Select(work => (item.State, Work: work)))
            .OrderBy(item => item.State.Deadline)
            .ThenBy(item => OperationsQueue.Priority(item.Work.Action))
            .ThenBy(item => item.State.CaseId, StringComparer.Ordinal)
            .Select((item, index) => new RankedWork(index + 1, item.State.CaseId, item.State.Deadline,
                item.State.Currency, item.Work.WorkId, item.Work.Action, item.Work.EvidenceRefs))
            .ToArray();

        return new(observedAt, orderedCases, queue);
    }
}
