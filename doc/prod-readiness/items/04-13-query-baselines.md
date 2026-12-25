# 04-13 — Baselines de latence SQL

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P2  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> Query latency baselines and ongoing index maintenance are documented.

## Lecture

Aucune baseline de latence ni procédure de maintenance d’index n’est documentée. Ce n’est pas bloquant pour un premier lancement si les P0 tiennent, mais on n’aura pas de référence pour dire plus tard « cette requête a ralenti ».

## Pistes

- Mesurer p95 des 10 requêtes les plus fréquentes après un test de charge.
- Planifier VACUUM/ANALYZE et la revue d’index.

## Pour les agents

- No latency baseline docs.
- P2 item; do after load test 11-07.
