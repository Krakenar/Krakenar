# 11-06 — Panne et retour de PostgreSQL

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 5 %  
**Statut :** Fail

**Énoncé de la checklist**

> Database downtime and recovery scenarios are tested; API timeouts and readiness behave correctly.

## Lecture

Aucun test n’arrête PostgreSQL pour voir ce que fait l’API. La seule sonde `/health` dépend de la base. Au démarrage, l’API migre avant d’écouter : si la base est absente, le processus ne démarre pas. Ces comportements doivent être observés, pas seulement supposés.

## Pistes

- Couper Postgres en staging et observer timeouts, erreurs et readiness.
- Séparer liveness et readiness.
- Vérifier le retour automatique quand la base revient.

## Pour les agents

- No DB downtime tests.
- Program.cs migrates and initializes platform before Run.
- Single /health includes DB check.
