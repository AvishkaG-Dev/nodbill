---
name: nb-test
description: Verify acceptance cases across domain, database, API and browser.
---

# nb-test

1. Read solution files, package scripts and CI before choosing commands. Run domain tests for pricing and transitions, integration tests against disposable PostgreSQL for authorization and concurrency, and component tests for interaction states. Use Playwright against the real local API for the complete journey.

2. Use the financial fixture in docs/examples/NB-004.md when relevant. Check duplicate actions, stale revisions and unavailable delivery. Record command, environment, expected and actual result per acceptance ID. Distinguish passed, failed, blocked and unrun. Return failures to their owning skill.
