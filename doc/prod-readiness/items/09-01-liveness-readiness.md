# 09-01 — Sondes liveness et readiness

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P0  
**Note :** 35 %  
**Statut :** Fail

**Énoncé de la checklist**

> Liveness endpoint verifies the process is alive; readiness checks required dependencies without creating excessive load.

## Lecture

Il existe une seule adresse `/health`, et elle interroge PostgreSQL. Si la base est lente, on ne distingue plus « le processus est mort » de « la base est indisponible ». Un orchestrateur qui redémarre sur liveness peut alors aggraver la panne. Il faut deux sondes : vivant, et prêt.

## Pistes

- Exposer `/health/live` sans dépendance.
- Exposer `/health/ready` avec un check DB léger.
- Brancher Docker/Nginx/monitor sur la bonne sonde.

## Pour les agents

- Startup maps only `/health` with AddDbContextCheck<KrakenarContext>.
- No /health/live vs /health/ready.
- Checklist sample uses /health/live.
