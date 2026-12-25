# 01-05 — Aucun secret dans le dépôt

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P0  
**Note :** 15 %  
**Statut :** Fail

**Énoncé de la checklist**

> No credentials, keys, tokens, or production connection strings are committed to source control or baked into images.

## Lecture

La configuration de production par défaut n’embarque pas de mot de passe de base. En revanche, des mots de passe, une clé de chiffrement et une clé de signature sont présents dans des fichiers suivis par Git : réglages Development, tests d’intégration et Compose. Même s’il s’agit de valeurs de développement, elles sont réutilisables et peuvent entrer dans l’image, car `.dockerignore` n’exclut pas `appsettings.Development.json`.

## Pistes

- Retirer les secrets des fichiers suivis ; utiliser User Secrets, variables d’environnement ou un coffre.
- Faire tourner (rotation) toute clé ou mot de passe déjà commis, y compris s’ils semblent locaux.
- Exclure `appsettings.Development.json` du contexte Docker.
- Ajouter un scan de secrets en CI (gitleaks ou équivalent).

## Pour les agents

- Committed secret kinds (do not print values): PostgreSQL passwords, default admin password, encryption key, JWT signing key.
- Files: `backend/src/Krakenar.Host/appsettings.Development.json`, `backend/tests/Krakenar.IntegrationTests/appsettings.json`, `compose.yaml`.
- Production `appsettings.json` has no connection string; runtime expects `POSTGRESQLCONNSTR_Krakenar` or `ConnectionStrings:PostgreSQL`.
- `backend/.dockerignore` does not exclude Development appsettings; Dockerfile `COPY . .` includes them in the build context.
- If asked to remediate, rotate first, then purge git history only with explicit user approval.
