# 09-06 — Métriques de bout en bout

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P1  
**Note :** 35 %  
**Statut :** Partial

**Énoncé de la checklist**

> Metrics cover request rate, p95/p99 latency, 4xx/5xx, process resources, Docker, Debian, and PostgreSQL.

## Lecture

Si un endpoint OTLP est configuré, l’API peut exporter des métriques ASP.NET, HttpClient, runtime, processus, SMTP et Npgsql. Ce n’est pas activé par défaut. Docker, Debian et PostgreSQL hôte ne sont pas couverts. Les percentiles p95/p99 ne servent que s’ils sont collectés et regardés.

## Pistes

- Brancher un collecteur OTLP en production.
- Ajouter node_exporter / cAdvisor / postgres_exporter.
- Définir les tableaux p95/p99 et 5xx.

## Pour les agents

- OpenTelemetry metrics registered only when OtlpEndpoint is non-empty.
- Meters: AspNetCore, HttpClient, Runtime, Process, Krakenar.Smtp, Npgsql.
- No host/Docker/Postgres exporter config in repo.
