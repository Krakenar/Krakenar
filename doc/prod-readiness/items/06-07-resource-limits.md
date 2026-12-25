# 06-07 — Limites CPU, mémoire, logs

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> CPU, memory, PID, and log-retention limits are set appropriately.

## Lecture

Aucun plafond CPU, mémoire, PID ou rétention de logs n’est défini. Un emballement peut consommer toute la VM, et les logs Docker peuvent remplir le disque. Ces limites se règlent dans Compose ou l’orchestrateur, pas dans le code C#.

## Pistes

- Fixer memory, cpus, pids_limit après un test de charge.
- Limiter les logs (`max-size`, `max-file`).
- Alerter si le conteneur est tué pour mémoire.

## Pour les agents

- compose.yaml has no deploy.resources, mem_limit, cpus, pids_limit, or logging opts.
