---
name: nb-history
description: Review business audit records, approval consistency and delivery retries.
---

# nb-history

1. Map each decision to the actor, organization, project, revision, UTC timestamp, outcome and correlation ID. Store immutable business history separately from diagnostic logs. Exclude credentials and unnecessary private content.

2. Confirm transaction boundaries and uniqueness for project CR numbers, schedule adjustments and outbox events. Replay a test delivery failure in an isolated fixture. Verify the approval stays committed, retries preserve the original receipt and a declined quote creates no CR. Record evidence for each invariant.
