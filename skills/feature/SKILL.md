---
name: feature
description: Manage current feature workflow - start, review, explain or complete
argument-hint: load|load-many|start|next-step|review|explain|complete-step|complete|clean
---

# Feature Workflow

Manages the full lifecycle of a feature from spec to merge.

## Working File

@context/current-feature.md

### File Structure

current-feature.md has these sections:

- `# Current Feature` - H1 heading with feature name when active
- `## Status` - Not Started | In Progress | Complete
- `## Goals` - Bullet points of what success looks like
- `## Notes` - Additional context, constraints, or details from spec
- `## History` - Completed features (append only)

## Task

Execute the requested action: $ARGUMENTS

| Action | Description |
|--------|-------------|
| `load` | Load a feature spec or inline description |
| `load-many` | Load goals from selected parts of a multi-step feature: `load-many <slug> @01 @03`. Always finish with `complete-step`, never `complete` |
| `start` | Begin implementation, create branch |
| `next-step` | Continue a multi-step feature on the same branch — no new branch |
| `review` | Check goals met, code quality |
| `explain` | Document what changed and why |
| `complete-step` | Commit current step on the same branch — no merge, no reset |
| `complete` | Commit, push, merge, reset |
| `clean` | Clear all History entries from current-feature.md |

For multi-step features that should land as one merge to main, use the cycle:
`load` → `start` → … → `complete-step` → `load` (next step) → `next-step` → … → `complete-step` → … → `complete` (final, merges everything).

See [actions/](actions/) for detailed instructions.

If no action provided, explain the available options.