# 09-05 — Exceptions gérées encore visibles

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P1  
**Note :** 15 %  
**Statut :** Fail

**Énoncé de la checklist**

> ASP.NET Core 10 handled-exception diagnostic suppression behaviour is reviewed so important failures are still observable.

## Lecture

Quand une exception est « gérée » et transformée en 400 ou 403, ASP.NET peut ne plus émettre le diagnostic d’erreur habituel. Le gestionnaire actuel ne journalise pas ces cas. On peut donc répondre proprement au client et ne rien voir côté exploitation. Ce comportement .NET 10 doit être revu et compensé par des logs.

## Pistes

- Journaliser chaque exception gérée, avec niveau adapté.
- Vérifier dans les diagnostics que les 5xx restent visibles.
- Ajouter un test qui affirme qu’une erreur importante produit un log.

## Pour les agents

- ExceptionHandler maps known exceptions and does not log.
- No ExceptionHandlerOptions review.
- AccountController logs invalid credentials at Warning only on some paths.
