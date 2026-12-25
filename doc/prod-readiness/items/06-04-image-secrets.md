# 06-04 — Pas de secrets dans l’image

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P0  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Secrets are not present in image layers, Dockerfiles, build arguments, or committed Compose files.

## Lecture

Le Dockerfile n’écrit pas de secret dans un ARG. Compose, lui, contient un mot de passe et une chaîne de connexion. Les fichiers Development peuvent entrer dans le contexte de build. Une image construite ainsi peut embarquer des réglages sensibles. Les secrets doivent arriver seulement au démarrage du conteneur.

## Pistes

- Retirer les secrets de Compose ; utiliser un fichier env non versionné ou un coffre.
- Exclure les appsettings de développement du contexte Docker.
- Inspecter l’historique des layers sans afficher les valeurs dans les tickets.

## Pour les agents

- Dockerfile ARG is only BUILD_CONFIGURATION.
- compose.yaml commits Postgres password and connection string.
- .dockerignore does not exclude appsettings.Development.json.
- Do not print secret values in reports or logs.
