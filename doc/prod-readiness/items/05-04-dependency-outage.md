# 05-04 — Panne de dépendance prévisible

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P1  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> Dependency outages fail predictably without exhausting request threads, connections, or memory.

## Lecture

Un fournisseur de messages en panne fait échouer le message, pas forcément toute l’API. Une panne PostgreSQL fait échouer les requêtes et la sonde `/health`. Faute de timeouts courts et de cloisonnement, une dépendance lente peut occuper workers et connexions. Le comportement n’est pas encore « échouer vite et clairement ».

## Pistes

- Timeouts + files d’attente bornées.
- Séparer liveness et readiness pour ne pas tuer le processus quand seule la base cligne.
- Documenter le 503 attendu côté client.

## Pour les agents

- Provider failure → message Failed.
- DB outage fails requests and /health because the only probe includes DbContext check.
- No bulkhead.
- Stuck Processing messages have no recovery path.
