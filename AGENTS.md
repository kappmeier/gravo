# AGENTS.md

Rules for agents and contributors working on gravo.

gravo is a vocabulary and grammar training application with flashcard-style repetition running on Linux and Windows.

## Branch organization

The build is done from the `master` branch. No direct pushes to `master`.

Branch names use one of these prefixes: `feature`, `fix`, `doc`, `chore`, `hotfix`, `test`, `release`. When an issue exists the format is `<prefix>/issue-<number>/<short-text>`, otherwise `<prefix>/<short-text>`.

## Git identity

Before the first commit of a session, set the local git identity:

```
git config user.name "Jan-Philipp Kappmeier"
git config user.email "jp.kappmeier@gmail.com"
```

## Feature implementation

Features are implemented with the superpowers workflow: brainstorming, writing-plans, executing-plans, and test-driven-development. Work starts from a plan, and each step is verified before moving on.

## Architecture Decision Records (ADRs)

Create an ADR for every significant architecture decision (architecture, tooling, convention,
process) and store it in `docs/adr/`. Create a copy of [0000-template.md](docs/adr/0000-template.md),
numbered sequentially and rename to `NNNN-short-title.md`.

For a new ADR, fill in the template sections: status, date, context & problem, options considered,
decision, consequences, links. Leave out optional sections if not applicable. ADRs start as
`proposed`; mark them `accepted` before the change is merged to `master`. Skip ADRs for small,
local changes. The decision of an accepted ADR should not be edited, only minor corrections (such
as fixing typos or formatting) and clarifications are allowed.

When planning a change, read the ADRs in `docs/adr/`. ADRs with status *Accepted* are binding;
*Proposed*, *Deprecated* and *Superseded* ones are not. If a plan or implementation would violate
an accepted ADR, stop and present the conflict to the user: name the ADR and the part of the plan
that contradicts it. Do not continue until the user decides:

1. Write a follow-up ADR that supersedes the old one, and mark the old one as *Superseded*, or
2. Adapt the plan so it follows the existing ADR

## Plan files

Plan files are not commited to branches.
