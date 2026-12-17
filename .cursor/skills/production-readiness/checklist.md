# ASP.NET Core 10 Web API — Production Readiness Checklist

**Locale:** English (Canada) (`en-CA`)  
**Target:** C# / .NET 10 Web API hosted in Docker on a Debian VM, behind Nginx, on Proxmox VE; PostgreSQL on a separate Debian VM  
**Version:** 1.0 · 2026-12-06  
**Use:** Copy into a repository, deployment ticket, or release runbook.

> **Release policy:** Every **P0** item must be complete or have a documented, approved exception. **P1** items should be complete before launch unless their risk is explicitly accepted. Mark **N/A** with a reason instead of silently skipping an item.

| Priority             | Meaning                                                                                                                             |
| -------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| **P0 — Blocker**     | Unacceptable security, data-loss, recovery, or functional risk; no production release without resolution or formal risk acceptance. |
| **P1 — Important**   | Strongly recommended for dependable production operations.                                                                          |
| **P2 — Improvement** | Useful enhancements that may follow the initial launch.                                                                             |

**Release details**

- Service / repository: ************\_\_************
- Release tag / image digest: **********\_**********
- Environment / URL: **************\_**************
- Reviewer(s): ****************\_\_****************
- Deployment date (YYYY-MM-DD): ********\_\_********
- Approved exceptions / ticket links: ******\_******

## 1. Build, code quality, and dependencies

- [ ] **P0** — Project targets `net10.0`; runtime, SDK, and container base images use supported, patched .NET 10 releases.
- [ ] **P0** — Deterministic release build succeeds in CI (`dotnet build -c Release`).
- [ ] **P0** — Test suite passes in CI (`dotnet test -c Release`).
- [ ] **P0** — Critical and high-severity findings in application and NuGet dependency scans are resolved or risk-accepted.
- [ ] **P0** — No credentials, keys, tokens, or production connection strings are committed to source control or baked into images.
- [ ] **P1** — Nullable reference types and relevant .NET analyzers are enabled; material warnings are resolved.
- [ ] **P1** — No blocking `.Result` / `.Wait()` in request paths; async I/O propagates `CancellationToken` as appropriate.
- [ ] **P1** — No temporary bypasses, debug endpoints, undocumented feature flags, or unfinished critical TODOs.
- [ ] **P1** — Libraries, SDKs, build tooling, and container images have pinned or otherwise reproducible versions.
- [ ] **P2** — Formatting, static analysis, and dependency update workflows are automated.

## 2. Authentication, authorization, and API security

- [ ] **P0** — All endpoints explicitly declare their access requirements; public endpoints are intentional.
- [ ] **P0** — Authentication tokens are validated for issuer, audience, signature, expiry, and relevant scopes/claims.
- [ ] **P0** — Resource-level authorization prevents cross-tenant / cross-user data access (BOLA/IDOR).
- [ ] **P0** — Privileged operations enforce server-side policy; client-provided user IDs and roles are never trusted.
- [ ] **P0** — Input DTOs are validated for required fields, size/range limits, formats, and permitted values.
- [ ] **P0** — Write DTOs prevent overposting / mass assignment of internal or privileged properties.
- [ ] **P0** — SQL is parameterized; untrusted URLs, paths, uploads, and deserialized content are constrained appropriately.
- [ ] **P0** — CORS allows only required origins, methods, and headers; credentials are not combined with broad origins.
- [ ] **P0** — HTTPS is enforced externally; cookies, if any, have appropriate `Secure`, `HttpOnly`, and `SameSite` settings.
- [ ] **P1** — Rate limits protect authentication and resource-intensive endpoints; `429` handling is defined.
- [ ] **P1** — Request body, upload, pagination, and payload limits are configured and tested.
- [ ] **P1** — OpenAPI/Swagger and administrative endpoints have an explicit production exposure policy.
- [ ] **P1** — Sensitive data is not returned inadvertently by entity serialization or error responses.
- [ ] **P1** — Abuse scenarios (credential stuffing, enumeration, replay, malicious uploads) are tested where relevant.

## 3. HTTP contracts, exception handling, and runtime behaviour

- [ ] **P0** — Global exception handling returns safe, consistent errors; stack traces and internal details are hidden in production.
- [ ] **P0** — Correct HTTP status codes are used for validation, authentication, authorization, conflicts, missing resources, and server errors.
- [ ] **P0** — Production configuration is active (`ASPNETCORE_ENVIRONMENT=Production`); development-only middleware is disabled.
- [ ] **P0** — Forwarded headers are processed only from known/trusted reverse proxies; HTTPS and client IP behaviour is tested behind Nginx.
- [ ] **P1** — API error payloads use a documented schema (for example, RFC 9457 Problem Details).
- [ ] **P1** — Timeouts and cancellation are defined for inbound requests and downstream operations.
- [ ] **P1** — POST/payment/job operations use idempotency protections when retries could duplicate work.
- [ ] **P1** — Breaking contract changes have a versioning and consumer migration plan.
- [ ] **P1** — Dates use unambiguous UTC/offset-aware representations; localization is explicit where relevant.
- [ ] **P1** — Response caching is absent or safely configured for authenticated / tenant-specific data.

## 4. PostgreSQL access and data integrity

- [ ] **P0** — Database is reachable only from authorized private network clients; TCP 5432 is not Internet-exposed.
- [ ] **P0** — The API uses a dedicated, least-privilege PostgreSQL role; no application superuser credentials.
- [ ] **P0** — Connection strings and DB credentials are injected securely at runtime.
- [ ] **P0** — Schema migrations are reviewed, tested against production-like data, and compatible with the deployment/rollback plan.
- [ ] **P0** — Automated, application-consistent PostgreSQL backups run; a restore test has succeeded.
- [ ] **P0** — Recovery point objective (RPO) and recovery time objective (RTO) are documented and achievable.
- [ ] **P1** — Connection pooling, command timeouts, and maximum DB connections are sized for combined API replicas.
- [ ] **P1** — High-traffic queries have appropriate indexes and reviewed execution plans; avoid obvious N+1 queries.
- [ ] **P1** — Read-only queries avoid unnecessary EF Core change tracking; pagination is enforced.
- [ ] **P1** — Transactions, unique constraints, and optimistic concurrency are used where business consistency requires them.
- [ ] **P1** — Storage growth, disk I/O, WAL, long-running queries, locks, and connection counts are monitored.
- [ ] **P1** — If point-in-time recovery is required, WAL archiving and recovery procedures are configured and tested.
- [ ] **P2** — Query latency baselines and ongoing index maintenance are documented.

## 5. Downstream dependencies and resiliency

- [ ] **P0** — Every required outbound HTTP/DB dependency has finite timeouts and failure handling.
- [ ] **P0** — Retry policies do not blindly replay non-idempotent requests; exponential backoff and jitter are considered.
- [ ] **P1** — Typed/named clients use `IHttpClientFactory` or an equivalent correct lifetime strategy.
- [ ] **P1** — Dependency outages fail predictably without exhausting request threads, connections, or memory.
- [ ] **P1** — Circuit breakers / concurrency limits are added where dependency behaviour justifies them.
- [ ] **P1** — Background workers respect shutdown cancellation and safely resume or retry jobs.

## 6. Docker images and container configuration (Web VM)

- [ ] **P0** — Images are built from trusted, maintained .NET 10 base images with current security patches.
- [ ] **P0** — Runtime container does not run as root; no `privileged: true` and no Docker socket mount.
- [ ] **P0** — API ports are not publicly exposed; for host-level Nginx, bind e.g. `127.0.0.1:8080:8080`.
- [ ] **P0** — Secrets are not present in image layers, Dockerfiles, build arguments, or committed Compose files.
- [ ] **P0** — Image tags or digests are recorded so the exact running release can be reproduced and rolled back.
- [ ] **P1** — Container has a restart policy, a meaningful health check, and a graceful shutdown timeout.
- [ ] **P1** — CPU, memory, PID, and log-retention limits are set appropriately.
- [ ] **P1** — Linux capabilities are minimized; `no-new-privileges` and read-only filesystems are evaluated.
- [ ] **P1** — Persistent files are stored in explicit, backed-up volumes; ephemeral container storage contains no critical data.
- [ ] **P1** — Container and dependency vulnerability scans are part of the release process.
- [ ] **P1** — Docker Compose configuration is version-controlled and validated (`docker compose config`).

## 7. Debian and Proxmox hardening

- [ ] **P0** — Proxmox and both Debian VMs run supported releases with security patches applied.
- [ ] **P0** — Proxmox administration and SSH are accessible only via trusted management networks or VPN.
- [ ] **P0** — SSH uses keys; direct root login and password authentication are disabled where operationally feasible.
- [ ] **P0** — A restrictive firewall policy is enforced and externally verified; Docker port-publishing behaviour is explicitly tested.
- [ ] **P0** — Public access is restricted to necessary services (typically TCP 443 and optional TCP 80 for redirects/ACME).
- [ ] **P0** — IPv4 and IPv6 exposure are both reviewed.
- [ ] **P1** — Proxmox administrator MFA, least-privilege accounts, and auditability are configured.
- [ ] **P1** — Automated security updates are configured and failures are monitored; planned reboot procedures exist.
- [ ] **P1** — QEMU Guest Agent, NTP/time synchronization, automatic VM start, and capacity alerts are configured.
- [ ] **P1** — Web and DB VMs have separate resource budgets and storage monitoring.
- [ ] **P1** — Unneeded packages, daemons, and listening ports are removed or disabled.

## 8. Nginx, TLS, and routing

- [ ] **P0** — Nginx proxies to the intended local API port and does not expose Kestrel directly.
- [ ] **P0** — Valid TLS certificate is installed; TLS 1.2/1.3 is enabled; insecure protocols are disabled.
- [ ] **P0** — Certificate renewal is automated and tested, with expiry monitoring.
- [ ] **P0** — HTTP redirects to HTTPS where applicable; DNS and virtual hosts resolve correctly.
- [ ] **P0** — Trusted proxy addresses and `X-Forwarded-*` handling are configured correctly end-to-end.
- [ ] **P1** — Proxy connection/read/send timeouts and client body limits are appropriate for the API.
- [ ] **P1** — Proxy does not accidentally allow arbitrary hostnames or leak server internals.
- [ ] **P1** — Access/error logs have retention, rotation, privacy controls, and usable correlation identifiers.
- [ ] **P1** — `nginx -t` runs before reload; rollback is available for configuration changes.

## 9. Health, logs, metrics, and alerting

- [ ] **P0** — Liveness endpoint verifies the process is alive; readiness checks required dependencies without creating excessive load.
- [ ] **P0** — An external monitor detects API downtime even when the Web VM is offline.
- [ ] **P0** — Alerts exist for failed backups, disk exhaustion, TLS expiry, and sustained HTTP 5xx errors.
- [ ] **P1** — Structured logs include trace/correlation IDs, route, status, and elapsed time without leaking sensitive data.
- [ ] **P1** — ASP.NET Core 10 handled-exception diagnostic suppression behaviour is reviewed so important failures are still observable.
- [ ] **P1** — Metrics cover request rate, p95/p99 latency, 4xx/5xx, process resources, Docker, Debian, and PostgreSQL.
- [ ] **P1** — Logs and metrics have defined retention, access controls, and alert ownership.
- [ ] **P2** — Distributed traces and dashboards span API-to-PostgreSQL/downstream calls.

## 10. Backups, disaster recovery, and rollback

- [ ] **P0** — Proxmox VM backups are stored independently of the physical host.
- [ ] **P0** — PostgreSQL has its own consistent backups; VM snapshots alone are not treated as sufficient DB protection.
- [ ] **P0** — A full PostgreSQL restore has been completed into an isolated environment and verified.
- [ ] **P0** — Recovery documentation includes secrets/keys, DNS, Nginx, VM provisioning, DB restore, and application redeployment.
- [ ] **P0** — Previous working container image and deployment configuration are retained for rollback.
- [ ] **P0** — A DB schema migration rollback / roll-forward strategy is documented; never assume dropping columns is instantly reversible.
- [ ] **P1** — Backup encryption, retention, off-site copies, and failure alerts are configured.
- [ ] **P1** — A full VM recovery and a clean Web VM rebuild have been rehearsed.
- [ ] **P1** — Single-host Proxmox availability limitations and accepted downtime are documented.

## 11. Testing and release validation

- [ ] **P0** — Integration tests exercise actual HTTP middleware, authorization, and PostgreSQL access.
- [ ] **P0** — Tests cover `401`, `403`, resource ownership, `400` validation, `404`, `409`, and unexpected `500` errors.
- [ ] **P0** — Production-like smoke tests pass through Nginx and TLS after deployment.
- [ ] **P0** — External network scan confirms that SSH, PostgreSQL, Kestrel, and Proxmox admin ports are not publicly reachable.
- [ ] **P0** — Container crash, Docker restart, and Web VM restart have been tested; the API recovers as designed.
- [ ] **P0** — Database downtime and recovery scenarios are tested; API timeouts and readiness behave correctly.
- [ ] **P1** — A representative load test establishes CPU, RAM, PostgreSQL connections, and latency headroom.
- [ ] **P1** — Data migration and rollback procedures were exercised on staging or a realistic test environment.
- [ ] **P1** — Release owner, rollback owner, escalation contacts, and deployment window are recorded.

## 12. Final go / no-go sign-off

| Decision check                                   | Result / evidence |
| ------------------------------------------------ | ----------------- |
| All P0 items complete or formally accepted       |                   |
| P1 exceptions documented with owner and due date |                   |
| Exact image digest / release version confirmed   |                   |
| Backup and restore evidence recorded             |                   |
| Security review / external port scan completed   |                   |
| Smoke tests through public HTTPS passed          |                   |
| Monitoring and alert delivery verified           |                   |
| Rollback path validated                          |                   |
| Deployment owner approval                        |                   |
| Operations / on-call approval                    |                   |

**Release decision:** ☐ GO ☐ NO-GO ☐ GO with approved exceptions  
**Approved by:** ********\_\_\_\_******** **Date:** ********\_\_\_\_********

---

## Useful validation commands

Execute selectively on the appropriate host; commands are verification aids, not a substitute for review.

```bash
# Build / tests (CI or developer host)
dotnet --info
dotnet build -c Release
dotnet test -c Release
dotnet list package --vulnerable --include-transitive

# Debian Web VM
cat /etc/os-release
sudo systemctl --failed
sudo ss -tulpn
sudo nginx -t
sudo docker compose config
sudo docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}'
sudo docker inspect <container-name> --format '{{.State.Health.Status}}'

# Debian PostgreSQL VM
sudo systemctl status postgresql
sudo ss -tulpn
sudo -u postgres psql -c 'SELECT version();'

# From an external host (adapt address and ports)
curl --fail --show-error --silent --verbose https://api.example.ca/health/live
```

## Reference documentation

- [.NET release and support policy](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support)
- [ASP.NET Core 10 middleware ordering](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0)
- [ASP.NET Core error handling](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0)
- [ASP.NET Core Kestrel security](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/security-considerations?view=aspnetcore-10.0)
- [Docker published ports](https://docs.docker.com/engine/network/port-publishing/)
- [Docker firewall interactions](https://docs.docker.com/engine/network/packet-filtering-firewalls/)
- [PostgreSQL continuous archiving and PITR](https://www.postgresql.org/docs/current/continuous-archiving.html)
- [OWASP API Security Top 10](https://owasp.org/API-Security/)

**Scope note:** This is a production-readiness template, not a claim that the target environment has passed any check. Apply environment-specific controls and document evidence before release.
