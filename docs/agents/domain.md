# Domain Docs

How engineering skills should consume this repo's domain documentation when exploring the codebase.

## Before exploring, read these

- `AGENTS.md` at the repo root.
- `docs/AI_CONTEXT.md` for the current product and technical context.
- Any relevant specification or plan document under `docs/` for the area being changed.

If a referenced optional document does not exist, proceed silently. Do not create new context or ADR documents just because the Matt Pocock skills mention them; this project only updates documents when a change alters the current effective product or technical position.

## File structure

This is a single-context Unity game repo. The current context entry points are:

```
/
├── AGENTS.md
└── docs/
    ├── AI_CONTEXT.md
    ├── AI_MAINTENANCE.md
    ├── README.md
    ├── 技术方案/
    ├── 数据表/
    ├── 界面设计/
    └── 美术资源/
```

## Use project vocabulary

When output names a domain concept, use the terms already established in `AGENTS.md`, `docs/AI_CONTEXT.md`, and the relevant `docs/` specification. Do not drift to new names for existing concepts.

## Document changes

Follow the repo rule: update documentation only when the implementation changes the current effective position. Replace old wording with the new current wording, and do not keep historical alternatives in the same document.
