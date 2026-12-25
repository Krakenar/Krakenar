# 06-06 — Restart, healthcheck, arrêt

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 30 %  
**Statut :** Fail

**Énoncé de la checklist**

> Container has a restart policy, a meaningful health check, and a graceful shutdown timeout.

## Lecture

Compose redémarre les conteneurs sauf arrêt manuel. Il n’y a ni HEALTHCHECK Docker, ni sonde Compose, ni délai d’arrêt gracieux. L’application a `/health`, mais Docker ne s’en sert pas. Un processus vivant mais incapable de joindre la base peut rester « up » sans être prêt.

## Pistes

- Ajouter un healthcheck vers `/health/ready` une fois les sondes séparées.
- Fixer `stop_grace_period` au-dessus du timeout d’arrêt ASP.NET.
- Garder `restart: unless-stopped` en prod.

## Pour les agents

- compose restart: unless-stopped on API and Postgres.
- No healthcheck in Compose or Dockerfile.
- No stop_grace_period.
- App exposes only /health.
