// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DisputeLab;

public enum EventKind
{
    NotificationOfChargeback, Chargeback, SubmissionReceipt, InformationSupplied,
    ChargebackReversed, SecondChargeback
}

public enum DefenseWindow { Open, NeedsReview, SubmittedOnTime, SubmittedLate }
public enum ConfirmationTiming { Awaiting, ReceivedOnTime, ReceivedLate }
public enum OperationsAction
{
    None, PrepareDefense, ReviewSubmissionEvidence, AwaitConfirmation,
    ReviewLateSubmission, MonitorReversal, ReconcileSecondChargeback
}

public enum FinancialOutcome { NoMovementObserved, Debited, ReversalProvisional, SecondChargeback }

public sealed record CaseContract(
    string CaseId, DateTimeOffset Deadline, string DeadlineSource,
    string TrustedReceiptRef, string Currency
);

public sealed record DisputeEvent(
    string EventId, EventKind Kind, DateTimeOffset OccurredAt, DateTimeOffset ReceivedAt,
    string? EvidenceRef = null, long? AmountMinor = null);

public sealed record CaseFile(CaseContract Contract, DisputeEvent[] Events);

public sealed record Delivery(
    string EventId, EventKind Kind, DateTimeOffset OccurredAt, DateTimeOffset ReceivedAt,
    string? EvidenceRef, long? AmountMinor, bool Duplicate);

public sealed record CaseState(
    string CaseId, DateTimeOffset ObservedAt, DateTimeOffset Deadline, string DeadlineSource,
    DefenseWindow DefenseWindow, ConfirmationTiming Confirmation, OperationsAction Operations,
    FinancialOutcome Financial, long NetMinor, string Currency, string? SubmissionEvidence,
    DefenseWindow ArrivalOnlyComparison, IReadOnlyList<Delivery> Timeline, IReadOnlyList<WorkItem> Queue);

public sealed record Walkthrough(CaseState Current, CaseState[] Snapshots);

public static class LabJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, false));
        options.Converters.Add(new UtcTimestampConverter());
        return options;
    }

    private sealed class UtcTimestampConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Expected a UTC timestamp string.");
            var value = reader.GetString();
            if (value is null ||
                !(value.EndsWith('Z') || value.EndsWith("+00:00", StringComparison.Ordinal)) ||
                !reader.TryGetDateTimeOffset(out var result) || result.Offset != TimeSpan.Zero)
                throw new JsonException("Timestamp must have an explicit UTC offset (Z or +00:00).");
            return result;
        }

        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.UtcDateTime);
    }
}
