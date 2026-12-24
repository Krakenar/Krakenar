---
name: production-readiness
description: Compare a repository against the ASP.NET Core 10 Web API production-readiness checklist and report pass, fail, N/A, and unknown items with evidence. Use when the user asks for a production readiness review, launch checklist, go/no-go assessment, or invokes production-readiness.
disable-model-invocation: true
---

# Production Readiness

Compare the current repository to [checklist.md](checklist.md). Read that file in full before scoring. Do not paraphrase checklist items. Use the checklist wording in the report.

## Goal

Produce an evidence-based readiness report. The checklist is the source of truth. A missing control is a finding. An item that the repository cannot prove is **Unknown**, not a pass.

## Hard rules

- Review the code, configuration, tests, CI, containers, and repository docs that exist on the current branch.
- Do not change production code, deployment files, or secrets unless the user asks.
- Do not mark an item **Pass** from absence of evidence.
- Mark **N/A** only with a reason. Do not skip an item silently.
- Host, network, backup, TLS, and external-scan items stay **Unknown** unless the user provides deployment evidence or asks to inspect a reachable environment.
- Run local build, test, or scan commands when they are needed to score a code item and the toolchain is available. Record the command and result.
- Do not print secret values. If a committed credential is found, report the file and the kind of secret.
- Write the report in English (Canada).

## Status values

| Status | Use when |
| --- | --- |
| Pass | Repository evidence, or a command you ran, shows the control is in place. |
| Fail | Evidence shows the control is missing, incomplete, or unsafe. |
| N/A | The control does not apply to this service. Include the reason. |
| Unknown | The repository cannot prove the control. Name the evidence that is still required. |

## Workflow

1. Read [checklist.md](checklist.md).
2. Identify the service boundary: Web API host, database access, containers, CI, and any frontend that is out of the API release.
3. Inspect the repository for each checklist item. Start with P0, then P1, then P2.
4. For code-verifiable items, cite files, configuration keys, middleware order, tests, or command output.
5. For environment items, record **Unknown** and the host evidence that would close them.
6. Write the report with the template below.
7. Give a release decision: **GO**, **NO-GO**, or **GO with approved exceptions**. Any unresolved P0 **Fail** or P0 **Unknown** is **NO-GO** unless the user has documented an approved exception.

## What the repository can usually prove

- Target framework, nullable settings, analyzers, and project warnings.
- CI build and test commands, when workflow files exist.
- Committed secrets, connection strings, and image build arguments.
- Endpoint authorization declarations, token validation, tenant or resource checks, DTO validation, and mass-assignment exposure.
- Exception handling, status codes, environment-specific middleware, forwarded headers, CORS, HTTPS redirection, rate limits, payload limits, and OpenAPI exposure.
- EF Core migrations, constraints, tracking, pagination, and unique indexes.
- Outbound client timeouts, retries, `IHttpClientFactory`, and hosted-service cancellation.
- Dockerfile user, published ports, health checks, and Compose configuration present in the repository.
- Health endpoints, logging, and test coverage for authentication and error status codes.

## What the repository usually cannot prove

- Proxmox, Debian patch level, SSH policy, firewall, IPv6 exposure, and public port scans.
- Nginx TLS certificates, renewal, and runtime forwarded-header behaviour behind the deployed proxy.
- PostgreSQL network isolation, least-privilege role, backups, restore tests, RPO, and RTO.
- Production smoke tests, restart recovery, database downtime drills, and alert delivery.
- Exact running image digest unless the release process records it.

## Report template

```markdown
# Production readiness report

**Service / repository:**
**Branch / commit:**
**Review date:**
**Decision:** GO / NO-GO / GO with approved exceptions

## Summary
One paragraph: P0 blockers, accepted unknowns, and whether a release is supportable from repository evidence.

| Priority | Pass | Fail | N/A | Unknown |
| --- | ---: | ---: | ---: | ---: |
| P0 | | | | |
| P1 | | | | |
| P2 | | | | |

## P0 blockers
- [section] item text — Fail or Unknown — evidence

## Section results
### 1. Build, code quality, and dependencies
- **P0** item text — Status — evidence or required evidence

Repeat for sections 2 through 11. Keep each item to its checklist wording, status, and evidence.

## Required evidence outside the repository
- Item and the host, scan, backup, or deployment proof still needed

## Exceptions
- None, or the approved exception, owner, and ticket
```

## Decision rules

- **NO-GO** when any P0 item is **Fail** or **Unknown** and no approved exception covers it.
- **GO with approved exceptions** only when every P0 gap has a documented approval.
- **GO** only when every P0 item is **Pass** or justified **N/A**, and P1 gaps are either closed or explicitly accepted.
- P1 and P2 findings belong in the report. They do not by themselves force **NO-GO** unless the user asks for a stricter gate.
