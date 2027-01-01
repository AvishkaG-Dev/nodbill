---
name: nb-performance
description: Measure and improve React rendering, API latency or PostgreSQL query cost.
---

# nb-performance

1. Choose one user journey and a repeatable fixture. Record environment, data size, build mode and baseline. For the UI capture request count, bundle size or render duration. For the API capture latency distribution, SQL count and rows returned.

2. Check query waterfalls, repeated renders, unbounded lists, N+1 reads and missing projections. Change one measured cause and rerun the same workload. Report before and after with sample size. Preserve tenant filters and correctness. If tooling is unavailable leave results unmeasured.
