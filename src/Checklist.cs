// Copyright (c) 2026 Pouria Jamali
// SPDX-License-Identifier: MIT

namespace DisputeLab;

public sealed record ChecklistInput(ChecklistRule[] Rules, ChecklistCase[] Cases);
public sealed record ChecklistRule(string Reason, string[] Required);
public sealed record ChecklistCase(string CaseId, string Reason, ChecklistDocument[] Documents);
public sealed record ChecklistDocument(string DocId, string Type, string Text);
public sealed record ChecklistGold(GoldCase[] Cases);
public sealed record GoldCase(string CaseId, string[] Required, EvidenceClaim[] Supported);
public sealed record ChecklistCandidate(CandidateCase[] Cases);
public sealed record CandidateCase(string CaseId, string[] Requested, EvidenceClaim[] Claims);
public sealed record EvidenceClaim(string RequirementId, string DocId);
public sealed record ChecklistScore(string[] MissingRequirements, EvidenceClaim[] OmittedAvailableEvidence,
    EvidenceClaim[] UnsupportedClaims, string[] ExtraRequirements);
public sealed record ChecklistTotals(int MissingRequirements, int OmittedAvailableEvidence, int UnsupportedClaims, int ExtraRequirements);
public sealed record ChecklistCaseReport(string CaseId, ChecklistScore FixedTemplate, ChecklistScore CapturedCandidate);
public sealed record ChecklistReport(int CaseCount, ChecklistTotals FixedTemplate, ChecklistTotals CapturedCandidate,
    ChecklistCaseReport[] Cases);

public static class Checklist
{
    private static readonly string[] FixedTemplate = ["order_record", "customer_communication", "delivery_confirmation"];

    public static ChecklistReport Compare(ChecklistInput input, ChecklistGold gold, ChecklistCandidate candidate)
    {
        var reasons = Index(input.Rules, rule => rule.Reason, "reason");
        var cases = Index(input.Cases, item => item.CaseId, "input case");
        var labels = Index(gold.Cases, item => item.CaseId, "gold case");
        var generated = Index(candidate.Cases, item => item.CaseId, "candidate case");
        if (cases.Count == 0 || !cases.Keys.ToHashSet().SetEquals(labels.Keys) || !cases.Keys.ToHashSet().SetEquals(generated.Keys))
            throw new InvalidDataException("Input, gold and candidate must contain the same nonempty set of case IDs.");

        var reports = new List<ChecklistCaseReport>();
        foreach (var item in input.Cases)
        {
            var documents = Index(item.Documents, document => document.DocId, "document");
            var label = labels[item.CaseId];
            var response = generated[item.CaseId];
            if (!reasons.TryGetValue(item.Reason, out var rule) ||
                !rule.Required.ToHashSet().SetEquals(label.Required) ||
                label.Supported.Any(claim => claim is null || !label.Required.Contains(claim.RequirementId) ||
                    !documents.TryGetValue(claim.DocId, out var document) || document.Type != claim.RequirementId))
                throw new InvalidDataException($"Gold contradicts the declared rules or documents for {item.CaseId}.");

            var fixedClaims = item.Documents.Where(document => FixedTemplate.Contains(document.Type))
                .Select(document => new EvidenceClaim(document.Type, document.DocId)).ToArray();
            var baseline = new CandidateCase(item.CaseId, FixedTemplate, fixedClaims);
            reports.Add(new(item.CaseId, Score(label, baseline), Score(label, response)));
        }
        return new(reports.Count, Total(reports.Select(item => item.FixedTemplate)),
            Total(reports.Select(item => item.CapturedCandidate)), reports.ToArray());
    }

    private static ChecklistScore Score(GoldCase gold, CandidateCase candidate)
    {
        if (candidate.Requested.Any(string.IsNullOrWhiteSpace) ||
            candidate.Claims.Any(claim => claim is null || string.IsNullOrWhiteSpace(claim.RequirementId) ||
                string.IsNullOrWhiteSpace(claim.DocId)))
            throw new InvalidDataException($"Candidate includes a blank ID for {candidate.CaseId}.");
        return new(
            gold.Required.Except(candidate.Requested).ToArray(),
            gold.Supported.Except(candidate.Claims).ToArray(),
            candidate.Claims.Except(gold.Supported).ToArray(),
            candidate.Requested.Except(gold.Required).ToArray());
    }

    private static ChecklistTotals Total(IEnumerable<ChecklistScore> scores) =>
        scores.Aggregate(new ChecklistTotals(0, 0, 0, 0), (total, score) => new ChecklistTotals(
            total.MissingRequirements + score.MissingRequirements.Length,
            total.OmittedAvailableEvidence + score.OmittedAvailableEvidence.Length,
            total.UnsupportedClaims + score.UnsupportedClaims.Length,
            total.ExtraRequirements + score.ExtraRequirements.Length));

    private static Dictionary<string, T> Index<T>(IEnumerable<T> items, Func<T, string> id, string kind) where T : class
    {
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is null || string.IsNullOrWhiteSpace(id(item)) || !result.TryAdd(id(item), item))
                throw new InvalidDataException($"Missing or duplicate {kind} ID.");
        }
        return result;
    }
}
