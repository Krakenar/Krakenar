# 06-01 — Images de base maintenues

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P0  
**Note :** 45 %  
**Statut :** Fail

**Énoncé de la checklist**

> Images are built from trusted, maintained .NET 10 base images with current security patches.

## Lecture

Le Dockerfile part des images officielles Microsoft .NET 10, ce qui est la bonne source. Les tags sont flottants, le workflow de publication pointe encore vers un Dockerfile qui n’existe plus, et l’image locale observée est en 10.0.11 alors que 10.0.16 est le patch de sécurité courant. On ne peut pas dire que l’image de release est à jour.

## Pistes

- Corriger le chemin Dockerfile dans `publish-docker.yaml` et `compose.yaml`.
- Rebuilder sur `aspnet:10.0.16` et scanner l’image.
- Épingler le digest.

## Pour les agents

- Dockerfile uses mcr.microsoft.com/dotnet/aspnet:10.0 and sdk:10.0.
- publish-docker.yaml file: backend/src/Krakenar/Dockerfile — path does not exist.
- Actual Dockerfile: backend/src/Krakenar.Host/Dockerfile.
- Local image runtime 10.0.11 vs current 10.0.16.
- compose postgres image is untagged `postgres`.
