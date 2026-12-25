# 04-11 — Supervision PostgreSQL

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Storage growth, disk I/O, WAL, long-running queries, locks, and connection counts are monitored.

## Lecture

Le dépôt peut exporter des métriques Npgsql si OpenTelemetry est branché. Cela ne couvre pas le disque, le WAL, les verrous ni la croissance de la VM base. Aucun tableau de bord ni alerte n’est versionné.

## Pistes

- Superviser disque, WAL, connexions, locks et requêtes longues sur la VM PostgreSQL.
- Alerter avant saturation disque.
- Conserver les métriques assez longtemps pour comparer.

## Pour les agents

- App metrics include Npgsql meter only when OTLP endpoint is set.
- No postgres_exporter, dashboards, or alert rules in repo.
- Host evidence required.
