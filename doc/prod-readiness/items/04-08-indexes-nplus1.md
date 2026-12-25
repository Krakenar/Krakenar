# 04-08 — Index et plans d’exécution

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P1  
**Note :** 60 %  
**Statut :** Partial

**Énoncé de la checklist**

> High-traffic queries have appropriate indexes and reviewed execution plans; avoid obvious N+1 queries.

## Lecture

Le modèle a beaucoup d’index, y compris des unicités realm + nom, et une migration dédiée a ajouté des index manquants. Les lectures chargent souvent les relations d’un coup. Il n’y a aucun plan `EXPLAIN` conservé. L’unicité d’email est surtout applicative, pas une contrainte unique en base. Sans revue de plans, on ne sait pas si les recherches resteront rapides avec le volume réel.

## Pistes

- Capturer `EXPLAIN ANALYZE` des recherches fréquentes sur un jeu réaliste.
- Ajouter une unicité base sur l’email normalisé par realm si la règle métier l’exige.
- Surveiller les requêtes lentes.

## Pour les agents

- HasIndex usage is widespread; migration AddMissingIndexes exists.
- Queriers use Include/ThenInclude and some AsSplitQuery.
- Email uniqueness is application-level RequireUniqueEmail.
- No EXPLAIN artifacts in repo. Status stays Partial/Unknown on plan review.
