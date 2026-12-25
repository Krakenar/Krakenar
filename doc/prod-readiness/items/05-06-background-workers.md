# 05-06 — Workers et arrêt propre

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P1  
**Note :** 50 %  
**Statut :** Partial

**Énoncé de la checklist**

> Background workers respect shutdown cancellation and safely resume or retry jobs.

## Lecture

Quartz attend la fin des jobs à l’arrêt, et les workers regardent le jeton d’annulation entre deux éléments. L’outbox peut reprendre un événement non publié. En revanche, un message passé en Processing puis interrompu n’est plus sélectionné. Avec des timeouts longs, l’arrêt peut aussi traîner. La reprise n’est donc que partielle.

## Pistes

- Reclaim des messages Processing trop vieux.
- Raccourcir les timeouts pour que `WaitForJobsToComplete` reste borné.
- Rendre les schedulers sûrs si plusieurs réplicas tournent.

## Pour les agents

- AddQuartzHostedService WaitForJobsToComplete = true.
- Workers ThrowIfCancellationRequested between items.
- FindDuePendingIdsAsync selects Pending only.
- MessageCannotBeCancelledException blocks cancel of Processing.
- Outbox unpublished rows remain eligible.
