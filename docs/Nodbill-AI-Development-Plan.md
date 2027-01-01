# Nodbill | Full-stack AI development plan

Use one coordinator for each feature. Keep one record of the user outcome, API agreement, implementation and test evidence across React and .NET. A developer can run every step in one coding session. Specialist skills are reusable instructions and do not require separate agents.

## How to start

1. Extract the companion ZIP into a staging directory. Merge AGENTS.md with any existing instructions and copy .agents and docs into the repository root. Keep existing project settings. The package contains instructions and templates only.
2. Use an agent that reads SKILL.md or point it directly at .agents/skills/nb-flow/SKILL.md. The prompts below are ordinary language. No custom CLI or slash commands are required.
3. Try “Use nb-flow to plan NB-001. Sign in and show only assigned projects. Stop after defining the contract and tests.”
4. Continue with “Implement NB-001 from its record. Run the applicable checks and report missing evidence.” For status only, ask “Read NB-001 and report the next unfinished step without editing files.”

## How work moves

| Stage | Owner | Required output |
| --- | --- | --- |
| Scope | nb-plan | Actor, outcome, exclusions and numbered acceptance cases |
| Contract | nb-contract | Roles, endpoint, payloads, errors, persistence and UI states |
| Build | nb-api and nb-web | A working path through both layers |
| Review | nb-access, nb-history, nb-performance as relevant | Findings with file references and corrective tests |
| Verify | nb-test | Acceptance cases mapped to actual results |
| Deliver | nb-release | Change summary, remaining risks, deployment and rollback notes |

The coordinator reads the feature record before each stage. It selects the smallest set of skills and records why any applicable check was skipped. A failed check returns to the owning skill. A changed contract reopens both implementations and their tests. Work resumes from the first unsupported claim.

For a UI-only change, use nb-web and nb-test. For a slow endpoint, measure with nb-performance, change the responsible layer and repeat the same measurement. For a financial decision, use every stage. Keep contract edits under one owner. Once agreed, frontend and backend can work independently with shared examples. Integrate against the real API before closing the feature.

## Suggested delivery order

| Slice | Demonstrable outcome | Critical check |
| --- | --- | --- |
| NB-001 | Sign in, select workspace and list projects | Switching workspaces clears old results and revoked access is enforced |
| NB-002 | Submit a request with a private attachment | Only authorized participants can download it |
| NB-003 | Estimate and publish a revision | Rate and schedule are frozen for that revision |
| NB-004 | Approve or decline and receive a PDF | Duplicate approval changes the due date once |
| NB-005 | Complete work and record an invoice | Billing changes independently from delivery |
| NB-006 | Track included and additional hours | Overruns trigger review without automatic billing |

Start with NB-001. Use the included NB-004 example to check the design before building the financial workflow. Defer card payments and subscription automation until the pilot workflow is proven.

## What belongs where

Keep product decisions in the release plan, implementation evidence in docs/features, reusable technical instructions in .agents/skills and automated enforcement in CI. Keep general React, Tailwind and ASP.NET references optional. Review external skills before importing them and record the reviewed version. Avoid duplicating the same rule across multiple skills.

The uploaded frontend plugin inspired stage tracking and resumable handoffs. This design removes mandatory ticket setup and separate agent processes. It adds a shared API agreement, tenant checks and transaction-level evidence for financial changes.
