# 03-01 — Erreurs globales sûres

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P0  
**Note :** 50 %  
**Statut :** Partial

**Énoncé de la checklist**

> Global exception handling returns safe, consistent errors; stack traces and internal details are hidden in production.

## Lecture

Un gestionnaire global transforme les erreurs connues en réponses structurées. Par défaut, le détail interne n’est pas exposé. Deux trous restent : le drapeau `ExposeErrorDetail` peut être allumé hors Development, et les données d’exception sont recopiées dans la réponse. Quand le détail est masqué, une erreur inattendue peut aussi sortir du gestionnaire maison et ne plus suivre le même format.

## Pistes

- Toujours produire une 500 générique en Production, sans message interne.
- Ne copier que des clés d’erreur autorisées.
- Journaliser l’exception complète côté serveur.
- Tester une 500 via HTTP.

## Pour les agents

- `ExceptionHandler` maps known exceptions to Problem Details.
- Unmapped exceptions become 500 only if `ExposeErrorDetail`; otherwise handler returns false.
- `ToError` copies exception.Message and all Data.
- Flag is config/env driven, not `IsProduction()`.
- No HTTP tests for 500 payloads.
