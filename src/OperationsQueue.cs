// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

namespace DisputeLab;

public sealed record WorkItem(string WorkId, OperationsAction Action, string[] EvidenceRefs);

internal static class OperationsQueue
{
    internal static int Priority(OperationsAction action) => action switch
    {
        OperationsAction.ReconcileSecondChargeback => 0,
        OperationsAction.ReviewSubmissionEvidence => 1,
        OperationsAction.PrepareDefense => 2,
        OperationsAction.ReviewLateSubmission => 3,
        OperationsAction.MonitorReversal => 4,
        OperationsAction.AwaitConfirmation => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    public static WorkItem[] Build(CaseContract contract, DefenseWindow window, ConfirmationTiming confirmation,
        FinancialOutcome financial, DisputeEvent? lastMovement, DisputeEvent? submittedReceipt,
        IReadOnlyCollection<DisputeEvent> observed)
    {
        var work = new List<WorkItem>();
        var notice = observed.FirstOrDefault(item => item.Kind == EventKind.NotificationOfChargeback);
        var confirmed = observed.FirstOrDefault(item => item.Kind == EventKind.InformationSupplied);
        if (financial == FinancialOutcome.SecondChargeback)
            Add(OperationsAction.ReconcileSecondChargeback, [lastMovement?.EventId]);
        if (window == DefenseWindow.NeedsReview)
        {
            var receiptIds = observed.Where(item => item.Kind == EventKind.SubmissionReceipt)
                .Select(item => item.EventId);
            Add(OperationsAction.ReviewSubmissionEvidence, [contract.DeadlineSource, confirmed?.EventId, .. receiptIds]);
        }
        if (window == DefenseWindow.Open)
            Add(OperationsAction.PrepareDefense, [contract.DeadlineSource, notice?.EventId]);
        if (window == DefenseWindow.SubmittedLate)
            Add(OperationsAction.ReviewLateSubmission, [contract.DeadlineSource, submittedReceipt?.EvidenceRef, submittedReceipt?.EventId]);
        if (financial == FinancialOutcome.ReversalProvisional)
            Add(OperationsAction.MonitorReversal, [lastMovement?.EventId]);
        if (window == DefenseWindow.SubmittedOnTime && confirmation == ConfirmationTiming.Awaiting)
            Add(OperationsAction.AwaitConfirmation, [submittedReceipt?.EvidenceRef, submittedReceipt?.EventId]);
        return work.OrderBy(item => Priority(item.Action)).ToArray();

        void Add(OperationsAction action, string?[] references) =>
            work.Add(new($"{contract.CaseId}/{action}", action, references.OfType<string>().Distinct().ToArray()));
    }
}
