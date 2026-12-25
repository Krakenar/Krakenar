# 01-03 — Suite de tests en CI

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P0  
**Note :** 45 %  
**Statut :** Fail

**Énoncé de la checklist**

> Test suite passes in CI (`dotnet test -c Release`).

## Lecture

Les tests unitaires et d’intégration passent en local, en Release. La CI ne lance que les tests unitaires, et sans configuration Release. Les 395 tests d’intégration PostgreSQL ne font donc pas partie du filet de sécurité avant merge. Une suite qui passe seulement sur un poste développeur ne suffit pas pour une mise en production.

## Pistes

- Exécuter `dotnet test -c Release` sans filtre Unit dans la CI.
- Ajouter un service PostgreSQL dans le workflow pour les tests d’intégration.
- Publier le rapport de tests comme artefact de CI.

## Pour les agents

- Local: unit tests 2413 passed; integration tests 395 passed against local Postgres on port 5446.
- CI filter is `--filter Category=Unit` and Debug build.
- Integration tests are `Category=Integration` and need PostgreSQL.
- Keep secrets out of workflow logs; inject the test connection string from CI secrets or a service container.
