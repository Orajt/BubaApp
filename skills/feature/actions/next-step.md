# Next-Step Action

Use when working on a complex feature in multiple steps on the **same** feature branch — no new branch is created.

1. Read current-feature.md — verify Goals are populated.
2. If empty, error: "Run /feature load first".
3. Verify the current git branch is **not** `main` (and not `master`). If it is, error: "next-step must run on an existing feature branch — use /feature start to create one, or checkout the branch first".
4. Set Status to "In Progress".
5. **Do not** create or checkout a branch — stay on the current one.
6. List the goals, then implement them one by one.
