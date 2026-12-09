# ADR 0002 · Replay by time of observation

An as-of time answers what the operator could see as of that UTC instant. A delivered confirmation with an earlier provider occurrence remains invisible until its receipt timestamp. Both the receipt and defense cutoff comparisons are inclusive. The walkthrough uses receipt timestamps, the cutoff if reached, and the requested endpoint. Event order in the timeline is delivery order. Observed monetary movements are projected in occurrence order.

The operations queue is derived from the visible snapshot, with one stable case/action ID per unresolved action type and references to the case contract or the supporting event and receipt. One action may take priority while another stays visible in the queue. A retry remains visible as a delivery while the queue and balance remain stable. This lab uses an in-memory projection. The queue does not dispatch work or persist operator acknowledgements.
