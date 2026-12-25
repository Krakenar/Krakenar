# 04-04 — Migrations revues et compatibles

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 40 %  
**Statut :** Partial

**Énoncé de la checklist**

> Schema migrations are reviewed, tested against production-like data, and compatible with the deployment/rollback plan.

## Lecture

Les migrations EF existent et les tests d’intégration les appliquent sur une base vide. Au démarrage, l’API migre toute seule si `Database:Migrate` est vrai, ce qui est le défaut. Il n’y a pas de revue écrite, ni d’essai sur des données proches de la production, ni de plan de retour arrière. Une migration qui change un type de colonne peut rendre le rollback naïf impossible.

## Pistes

- Migrer en étape de déploiement, pas forcément au boot de chaque réplica.
- Tester les migrations sur une copie anonymisée.
- Documenter roll-forward vs rollback pour chaque release.
- Relire les `Down()` destructeurs avant de s’en servir.

## Pour les agents

- Migrations live under `Krakenar.EntityFrameworkCore.PostgreSQL/Migrations/`.
- Program.cs migrates before Run when Database.Migrate is true (default).
- Integration tests call MigrateAsync on empty per-class databases.
- AddOutbox changed Events.EventId integer → bigint.
- CI does not run integration tests.
