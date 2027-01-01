---
name: nb-web
description: Implement React TypeScript pages with Tailwind, TanStack Router and Query.
---

# nb-web

1. Keep file routes thin in src/routes. Put pages, domain components, API calls, queries, mutations and schemas under src/features/<feature>. Share reusable UI through src/components. Use the existing Tailwind tokens and keyboard-accessible controls.

2. Use typed route parameters, validated search filters and query keys containing organization, resource and filters. Clear stale identity data on workspace or account changes. Include pending, empty, denied, conflict and retry states. Wait for confirmed approval before updating totals. Invalidate affected lists, details and dashboard.

3. Verify mobile and desktop layouts, focus and keyboard flow. Record the live API response used and any mock-only coverage.
