# 03-09 — Dates UTC non ambiguës

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 45 %  
**Statut :** Partial

**Énoncé de la checklist**

> Dates use unambiguous UTC/offset-aware representations; localization is explicit where relevant.

## Lecture

PostgreSQL stocke des horodatages avec fuseau, et plusieurs mappings convertissent vers UTC. En revanche, beaucoup de codes utilisent encore `DateTime.Now`, donc l’heure locale du serveur. Selon le fuseau de la VM, une expiration ou un horodatage d’événement peut glisser. Le contrat JSON n’impose pas clairement le suffixe UTC.

## Pistes

- Remplacer `DateTime.Now` par `DateTime.UtcNow` ou une horloge injectée.
- Sérialiser les dates avec offset (`Z` ou `+00:00`).
- Ajouter un test qui échoue si une réponse contient une date sans fuseau.

## Pour les agents

- EF columns are timestamptz; mappers often call `AsUniversalTime()`.
- `DateTime.Now` remains in HttpApplicationContext, HttpContextExtensions, OutboxProcessor, EventStore, Message schedule, expiry helpers.
- JSON options do not force DateTime Kind.
- Prefer injecting TimeProvider for testability.
