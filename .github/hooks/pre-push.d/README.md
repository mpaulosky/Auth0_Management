# Pre-push steps

`.github/hooks/pre-push` runs its guards, then each `NN-name.sh` here in name
order, with `bash`, from the repo root, each in its own process.

- Exit 0 to pass, 78 to skip (print the reason first), anything else to fail.
  The first failure stops the push and the hook names the step.
- `PREPUSH_OUT` is a temp folder shared by the run's steps. The hook removes it
  when it ends.
- `PREPUSH_FAST=1` asks for a fast variant. Each step decides what that means.
  It is honoured only on a run by hand.
- Steps run only repo-owned tools and download nothing at push time.

Run by hand: `.github/hooks/pre-push < /dev/null`, or
`PREPUSH_ONLY=10,30 .github/hooks/pre-push < /dev/null` for some steps only.
