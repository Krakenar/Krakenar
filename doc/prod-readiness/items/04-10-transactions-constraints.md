# 04-10 — Transactions, unicité, concurrence

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P1  
**Note :** 75 %  
**Statut :** Partial

**Énoncé de la checklist**

> Transactions, unique constraints, and optimistic concurrency are used where business consistency requires them.

## Lecture

Chaque commande s’exécute dans une transaction. Plusieurs unicités sont en base. La concurrence des agrégats repose sur la version d’événement, pas sur un jeton EF. Un conflit de version ou une unicité peut encore remonter en 500 plutôt qu’en 409. L’email n’a pas de contrainte unique SQL.

## Pistes

- Mapper les conflits de concurrence et d’unicité vers 409.
- Ajouter les contraintes uniques manquantes en base.
- Documenter le modèle de concurrence événementielle.

## Pour les agents

- TransactionalCommandBus + TransactionManager wrap commands.
- Unique indexes include realm+id, unique names, events (StreamId, Version).
- Projectors throw InvalidStreamVersionException on version mismatch.
- No EF IsConcurrencyToken/xmin.
- IncorrectOneTimePasswordException commits to persist attempt count.
