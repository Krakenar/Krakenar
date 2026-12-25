# 05-05 — Coupe-circuits et plafonds

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P1  
**Note :** 15 %  
**Statut :** Fail

**Énoncé de la checklist**

> Circuit breakers / concurrency limits are added where dependency behaviour justifies them.

## Lecture

Il n’y a pas de coupe-circuit Polly ou équivalent vers SMTP et les API de messages. Les jobs Quartz empêchent seulement deux exécutions concurrentes dans le même processus. Si SendGrid répond en 30 secondes, le worker continue d’enchaîner sans se protéger.

## Pistes

- Ajouter un circuit breaker et une limite de concurrence par fournisseur.
- Utiliser `Microsoft.Extensions.Http.Resilience` pour les HttpClient.
- Mesurer d’abord les latences réelles des fournisseurs.

## Pour les agents

- No Polly / Http.Resilience / circuit breaker found.
- Quartz DisallowConcurrentExecution is per process.
- Message batch size 10 sequential; outbox batch 100 sequential.
