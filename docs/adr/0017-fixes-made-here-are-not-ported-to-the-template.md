# 0017. Fixes made here are not ported to the Template

- **Status:** Accepted
- **Date:** 2026-12-01
- **Supersedes:** [ADR 0016](0016-fixes-to-template-owned-files-are-tracked-for-the-port.md), in full

## Context

ADR 0016 said that this repo's fixes to the files it shares with the Template would be ported into the Template, that one issue in the
Template's repo, issue 226 there, tracked them, and that every PR changing one of those files added a comment to it. That issue holds 49
comments. ADR 0016 also allowed applying the Template here again once the port landed.

Keeping the comments right cost more than it gave. Each comment was written in another repo, so it was an outward-facing step the owner
had to approve, and it went stale whenever a later round changed the files. PR #142's final review was rejected in part for a port
comment that called a test replaced when it had been rewritten in place, and other PRs needed follow-up comments to correct earlier
ones.

On 2026-12-01 the owner decided to stop posting port notes, then settled the rest: no port is planned at all.

## Decision

- **No port into the Template is planned, ever.** Nothing here is collected, listed or kept for one.
- **This repo's versions of those files are its own,** as ADR 0014 says. A fix to one is a fix to this repo, like any other.
- **The Template is never applied to this repo again.** ADR 0014's rule holds with no condition; ADR 0016's "until the port lands" is
  gone with the port.
- **No comment on the Template's issue for a PR here,** and a review doesn't check for one. That covers PRs already open when this was
  decided.
- **PRs don't list the files ADR 0016 listed.** A PR body has no section for them, and no check asks for one.
- **Issue 226 in the Template's repo is closed.** After this ADR merges, the owner's approved closing comment is posted on it and it is
  closed as not planned. Its existing comments stay as they are.
- **ADR 0016's file list stays in its text, as history only.** Nothing here acts on it, and it isn't deleted.

## Consequences

- A PR that changes one of those files has no extra step outside this repo and needs no approval for an outward-facing comment.
- Whatever this repo fixed after issue 226's last comment isn't recorded outside this repo. Anyone who wants it later finds it in this
  repo's history.
- Issue 226 ends with its closing comment; nothing is added after it.
- Whether new repos still start from the Template is undecided, and outside this ADR. This ADR covers this repo only.
- As in ADR 0014, this repo's files and release posts don't name or link the Template's repo or its issues. The issue is named in words
  only, as in ADR 0016.
