# 04-09 — Lectures sans tracking et pagination

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P1  
**Note :** 85 %  
**Statut :** Partial

**Énoncé de la checklist**

> Read-only queries avoid unnecessary EF Core change tracking; pagination is enforced.

## Lecture

Les lecteurs utilisent largement `AsNoTracking`, et la recherche impose une limite. C’est le bon réflexe pour une API. Quelques requêtes de workers suivent encore les entités, et l’historique d’événements d’un agrégat peut être long. Le contrôle est presque tenu.

## Pistes

- Passer les lectures de jobs en `AsNoTracking` quand aucune écriture n’est prévue.
- Garder le plafond de pagination côté serveur, jamais seulement côté UI.

## Pour les agents

- Queriers under EntityFrameworkCore/Queriers use AsNoTracking extensively.
- Search default limit 10, max 100.
- FindDuePendingIdsAsync and some write loads still track.
- Event store FetchAsync loads full streams by design.
