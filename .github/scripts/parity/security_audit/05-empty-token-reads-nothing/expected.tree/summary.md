<!-- security-audit -->
# Security audit of `o/r`

**1 finding**: settings that fall short of .github/security-audit.json, or that the audit couldn't read.

## Audit token

Findings:

- GH_TOKEN is empty, so nothing was read. Set the SECURITY_AUDIT_TOKEN secret in the security-audit environment (see .github/workflows/security-audit.yml).

