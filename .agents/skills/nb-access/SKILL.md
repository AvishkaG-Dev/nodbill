---
name: nb-access
description: Review tenant isolation, identity and private resource visibility in owned application code.
---

# nb-access

1. Trace the signed-in identity from MSAL through API validation and the external identity mapping to current organization and project membership. Entra directory ID alone does not identify a studio.

2. Use synthetic fixtures for two organizations, assigned and unassigned staff, customer members and designated approvers. Assert denied operations leave data unchanged. Verify private storage downloads, exports, notification recipients, PDF contents and client cache boundaries.

3. Report affected acceptance case, code location, expected control, observed evidence and regression test. Separate unverified questions from confirmed defects.
