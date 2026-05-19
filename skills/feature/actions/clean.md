# Clean Action

Clears the History section of current-feature.md, leaving only the empty template.

1. Read current-feature.md
2. Remove all bullet-point entries from the `## History` section — keep the `## History` heading itself
3. Leave the Current Feature, Status, Goals, and Notes sections untouched (do not reset an in-progress feature)
4. Write the cleaned file back

The result should look like:

```
# Current Feature

## Status

## Goals

## Notes



## History
```

Do not archive or save the removed history entries anywhere — they are intentionally discarded.
