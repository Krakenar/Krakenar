# 06-02 — Conteneur non-root

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P0  
**Note :** 85 %  
**Statut :** Partial

**Énoncé de la checklist**

> Runtime container does not run as root; no `privileged: true` and no Docker socket mount.

## Lecture

Le Dockerfile passe à l’utilisateur applicatif non-root, et le conteneur local tourne bien sous l’UID 1654. Compose n’active ni privileged ni le socket Docker. Il reste à figer `user:` dans le manifeste de prod et à vérifier l’image réellement déployée, car le Compose actuel ne construit même pas le bon Dockerfile.

## Pistes

- Garder `USER $APP_UID`.
- Ajouter `user:` dans Compose de production.
- Vérifier `docker inspect` après chaque déploiement.

## Pour les agents

- Dockerfile base stage: USER $APP_UID; final inherits.
- Local inspect: User=1654.
- compose.yaml has no privileged and no docker.sock.
- Compose user not set; production runtime identity still needs deploy evidence.
