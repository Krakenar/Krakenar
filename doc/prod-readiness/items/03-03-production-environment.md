# 03-03 — Configuration Production active

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P0  
**Note :** 25 %  
**Statut :** Fail

**Énoncé de la checklist**

> Production configuration is active (`ASPNETCORE_ENVIRONMENT=Production`); development-only middleware is disabled.

## Lecture

Le pipeline ne change presque pas selon l’environnement. Swagger et le détail d’erreur dépendent de drapeaux. Compose et le conteneur local tournent en Development. L’image Docker ne fixe pas Production. Sans preuve que l’hôte de prod pose bien `ASPNETCORE_ENVIRONMENT=Production` et laisse les drapeaux éteints, ce contrôle n’est pas tenu.

## Pistes

- Fixer `ASPNETCORE_ENVIRONMENT=Production` dans le déploiement, pas dans un fichier de dev.
- Désactiver Swagger / Basic / détail d’erreur dès que l’environnement est Production.
- Interdire le déploiement du Compose de développement.

## Pour les agents

- `Startup.Configure` does not branch on environment.
- `compose.yaml` and local container set Development.
- Dockerfile does not set ASPNETCORE_ENVIRONMENT.
- Official images default to Production only if the orchestrator does not override it.
- No `appsettings.Production.json`.
