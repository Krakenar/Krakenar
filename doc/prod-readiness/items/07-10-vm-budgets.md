# 07-10 — Budgets CPU/RAM/disque séparés

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Web and DB VMs have separate resource budgets and storage monitoring.

## Lecture

La checklist place l’API et PostgreSQL sur deux VM. Chaque machine doit avoir CPU, RAM et disque dimensionnés, avec surveillance du stockage. Le Compose de développement les met ensemble, ce qui n’est pas la cible de prod. Les budgets réels ne sont pas documentés.

## Pistes

- Séparer Web VM et DB VM.
- Fixer les quotas Proxmox.
- Alerter sur le disque de chaque VM.

## Pour les agents

- compose.yaml colocates API and Postgres for local use.
- Production budgets Unknown.
