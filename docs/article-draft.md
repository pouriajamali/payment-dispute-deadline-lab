# The 12:03 webhook and the 11:59 defense

A case with a 12:00 UTC cutoff records a submission receipt at 11:59. The webhook arrives at 12:03. A dashboard keyed to webhook receipt flags the defense as late. An operator checking the original receipt sees a different result.

I built a small C# replay around those three facts. The case contract supplies the deadline, the submission receipt supplies the time of defense, and the webhook supplies the time the confirmation became visible. The output also tracks the observed financial state. In the fixture a reversal is provisional, its retry leaves the result unchanged, and a second chargeback changes the balance again.

The repository includes the synthetic trace, its expected outcome, and a two-row timeline. Replaying the trace makes the difference visible one event at a time.

A follow-up adds snapshots by receipt time and an evidence-linked queue. At 12:14 the queue asks the operator to monitor the reversal. At 12:15 the retry is visible while the task stays the same. At 12:21 the second chargeback changes the task and the balance.

Suggested résumé line: “Built a replayable disputes workflow that separates evidence deadlines from late confirmations and subsequent chargeback events.”
