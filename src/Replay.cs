// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

namespace DisputeLab;

public sealed class Replay(TimeProvider clock)
{
    private const long MaxExactDemoInteger = 9_007_199_254_740_991;

    public CaseState Run(CaseFile file)
    {
        Validate(file);
        var contract = file.Contract;
        var observedAt = clock.GetUtcNow();
        var deliveries = new List<Delivery>();
        var canonical = new Dictionary<string, DisputeEvent>(StringComparer.Ordinal);
        foreach (var item in file.Events.Where(item => item.ReceivedAt <= observedAt)
                     .OrderBy(item => item.ReceivedAt).ThenBy(item => item.EventId, StringComparer.Ordinal))
        {
            var duplicate = !canonical.TryAdd(item.EventId, item);
            if (duplicate && canonical[item.EventId] != item with { ReceivedAt = canonical[item.EventId].ReceivedAt })
                throw new InvalidDataException($"Conflicting payloads share event ID {item.EventId}.");
            deliveries.Add(new(item.EventId, item.Kind, item.OccurredAt, item.ReceivedAt,
                item.EvidenceRef, item.AmountMinor, duplicate));
        }

        var evidence = canonical.Values
            .Where(item => item.Kind == EventKind.SubmissionReceipt && item.EvidenceRef == contract.TrustedReceiptRef)
            .ToArray();
        var receipt = evidence.Select(item => item.OccurredAt).Distinct().Count() == 1 ? evidence[0] : null;
        var confirmation = canonical.Values
            .Where(item => item.Kind == EventKind.InformationSupplied)
            .MinBy(item => item.ReceivedAt);
        var timing = confirmation is null ? ConfirmationTiming.Awaiting
            : confirmation.ReceivedAt <= contract.Deadline ? ConfirmationTiming.ReceivedOnTime
            : ConfirmationTiming.ReceivedLate;

        var window = (receipt, confirmation, observedAt <= contract.Deadline) switch
        {
            ({ } proof, _, _) => proof.OccurredAt <= contract.Deadline
                ? DefenseWindow.SubmittedOnTime : DefenseWindow.SubmittedLate,
            (null, null, true) when canonical.Values.All(item => item.Kind != EventKind.SubmissionReceipt) => DefenseWindow.Open,
            _ => DefenseWindow.NeedsReview
        };
        var comparison = confirmation is null ? DefenseWindow.NeedsReview
            : confirmation.ReceivedAt <= contract.Deadline ? DefenseWindow.SubmittedOnTime
            : DefenseWindow.SubmittedLate;

        var movements = canonical.Values
            .Where(item => item.AmountMinor.HasValue)
            .OrderBy(item => item.OccurredAt).ThenBy(item => item.EventId, StringComparer.Ordinal).ToArray();
        if (movements.Select(item => item.OccurredAt).Distinct().Count() != movements.Length)
            throw new InvalidDataException("Financial movements require distinct occurrence timestamps.");

        var financial = movements.LastOrDefault()?.Kind switch
        {
            EventKind.Chargeback => FinancialOutcome.Debited,
            EventKind.ChargebackReversed => FinancialOutcome.ReversalProvisional,
            EventKind.SecondChargeback => FinancialOutcome.SecondChargeback,
            _ => FinancialOutcome.NoMovementObserved
        };
        var net = movements.Sum(item => item.Kind == EventKind.ChargebackReversed
            ? item.AmountMinor!.Value : -item.AmountMinor!.Value);

        if (net is < -MaxExactDemoInteger or > MaxExactDemoInteger)
            throw new InvalidDataException("Net movement exceeds the exact integer range of the demo.");

        var action = (window, timing, financial) switch
        {
            (_, _, FinancialOutcome.SecondChargeback) => OperationsAction.ReconcileSecondChargeback,
            (DefenseWindow.NeedsReview, _, _) => OperationsAction.ReviewSubmissionEvidence,
            (DefenseWindow.Open, _, _) => OperationsAction.PrepareDefense,
            (DefenseWindow.SubmittedLate, _, _) => OperationsAction.ReviewLateSubmission,
            (_, _, FinancialOutcome.ReversalProvisional) => OperationsAction.MonitorReversal,
            (_, ConfirmationTiming.Awaiting, _) => OperationsAction.AwaitConfirmation,
            _ => OperationsAction.None
        };

        return new(contract.CaseId, observedAt, contract.Deadline, contract.DeadlineSource,
            window, timing, action, financial, net, contract.Currency, receipt?.EvidenceRef, comparison, deliveries);
    }

    private static void Validate(CaseFile file)
    {
        var contract = file.Contract;
        if (string.IsNullOrWhiteSpace(contract.CaseId) || string.IsNullOrWhiteSpace(contract.DeadlineSource) ||
            string.IsNullOrWhiteSpace(contract.TrustedReceiptRef) || contract.Currency is not { Length: 3 } ||
            !contract.Currency.All(char.IsAsciiLetterUpper) || contract.Deadline.Offset != TimeSpan.Zero)
            throw new InvalidDataException("Case ID, deadline source, trusted receipt reference, currency and UTC deadline are required.");

        foreach (var item in file.Events)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.EventId) || !Enum.IsDefined(item.Kind) ||
                item.OccurredAt.Offset != TimeSpan.Zero || item.ReceivedAt.Offset != TimeSpan.Zero ||
                item.ReceivedAt < item.OccurredAt)
                throw new InvalidDataException("Every event needs an ID, a supported kind and ordered UTC timestamps.");

            var movement = item.Kind is EventKind.Chargeback or EventKind.ChargebackReversed or EventKind.SecondChargeback;
            if (movement ? item.AmountMinor is null or <= 0 or > MaxExactDemoInteger : item.AmountMinor.HasValue)
                throw new InvalidDataException($"Invalid minor-unit amount for event {item.EventId}.");
        }
    }
}

public sealed class FixedClock(DateTimeOffset at) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => at.ToUniversalTime();
}
