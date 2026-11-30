#!/usr/bin/env dotnet
#:include Gh.cs
#:include SecurityAudit.cs
#:property PublishAot=false
// Audit the repository's security settings on GitHub against .github/security-audit.json, and keep one squad:river tracking issue in step
// with what it finds (issue #9). SecurityAudit.cs holds the logic; Gh.cs the argument parser and Script.Run.
//
// Called by .github/workflows/security-audit.yml, after a step that builds it (dotnet build .github/scripts/security_audit.cs), in two steps
// with two tokens:
//
//     dotnet run --no-build --file .github/scripts/security_audit.cs -- --audit --repo OWNER/NAME --baseline .github/security-audit.json \
//         --results RESULTS --report "$GITHUB_STEP_SUMMARY"
//     dotnet run --no-build --file .github/scripts/security_audit.cs -- --track --repo OWNER/NAME --results RESULTS --run-url URL
//
// --audit only reads, with the SECURITY_AUDIT_TOKEN fine-grained token in GH_TOKEN: open Dependabot and code scanning alerts, secret
// scanning and push protection, branch protection and the rulesets on main, the Actions permissions, deploy keys and webhooks, and the
// names (never the values) of the Actions, Dependabot and environment secrets. It writes the sections to RESULTS as JSON, appends the
// Markdown report to --report, and prints only counts and section titles. An endpoint it can't read is a finding. GH_TOKEN set but empty
// (the secret isn't set) is one finding that names the secret; GH_TOKEN unset uses gh's own login, for a run by hand.
//
// The report is public on a public repository: anyone can read the issue, and anyone signed in to GitHub the run's summary. So it holds the
// settings findings and counts, never an alert's details, a bypass actor, a deploy key, a webhook or a secret name outside the baseline:
// an open alert is its number and a link to it, built from --repo.
//
// --track reads RESULTS, with the job's GITHUB_TOKEN in GH_TOKEN, and opens or updates the one open issue titled "Security audit: findings"
// that github-actions[bot] opened with the squad:river label when there are findings, or comments on it and closes it when there are none.
//
// Exit 0 when the audit ran, whatever it found (the issue is the signal); 1 when a gh call or a file read or write fails (the exception on
// stderr); 2 on a usage error.
using Baseline;

return Script.Run((stdout, stderr) => SecurityAudit.Run(args, stdout, stderr));
