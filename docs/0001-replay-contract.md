# ADR 0001 · Reconstruct a case from observed deliveries

Use the case contract's UTC cutoff and authority reference. Treat the cutoff as inclusive. A trusted receipt reference yields a submission time only when the matching receipt records agree on that time. Compare first confirmation receipt to the cutoff independently. Once the cutoff passes without adequate proof, request review. The arrival-only comparison shows why the confirmation timestamp cannot decide the submission result.

Store an occurrence and a receipt time for each event. Expose only deliveries received at or before the injected clock. Keep the first delivery of each event ID for projection. A retry may change its receipt time. Conflicting canonical fields for the same ID invalidate the visible trace. Compute observed movements using occurrence order and exact integer minor units. A reversal gives a provisional outcome. A subsequent second chargeback changes that financial state. Stable IDs distinguish logical events in the fixture. Adyen documents the shared dispute-level PSP reference, so the synthetic event ID is a separate field.

This case assumes its immutable case contract was available before the timeline, event occurrence never follows its receipt, and financial movements have distinct occurrence timestamps. Amounts and net are restricted to the exact browser integer range (±2^53−1). Calculation is in memory for one validated trace. A movement reflects an observed dispute event. Bank settlement, fee handling, partial reversals, and other scheme paths have separate contracts.

Adyen reference: [Dispute webhooks](https://docs.adyen.com/risk-management/disputes-api/dispute-notifications/) · [Disputes API flow](https://docs.adyen.com/risk-management/disputes-api).
