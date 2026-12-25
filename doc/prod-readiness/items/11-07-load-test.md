# 11-07 — Test de charge

**Section :** 11. Testing and release validation  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> A representative load test establishes CPU, RAM, PostgreSQL connections, and latency headroom.

## Lecture

Aucun test de charge n’est présent. On ne connaît donc pas la marge CPU, mémoire, connexions SQL et latence. Dimensionner les limites Docker ou le pool SQL sans ces chiffres reste une estimation.

## Pistes

- Lancer un scénario représentatif (k6, NBomber).
- Noter CPU, RAM, connexions et p95.
- Garder une marge avant saturation.

## Pour les agents

- No k6/NBomber/JMeter/BenchmarkDotNet load suite.
