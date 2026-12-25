# 06-03 — Ports API non publics

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P0  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> API ports are not publicly exposed; for host-level Nginx, bind e.g. `127.0.0.1:8080:8080`.

## Lecture

Compose publie l’API sur `8096:8080` sans la restreindre à localhost. Docker écoute alors sur toutes les interfaces, IPv4 et IPv6. Si Nginx est sur la même VM, Kestrel ne doit être joignable qu’en local. Le dépôt ne montre pas ce bind, et le conteneur local confirme l’exposition large.

## Pistes

- Publier `127.0.0.1:8080:8080` derrière Nginx.
- Ne pas publier PostgreSQL hors réseau privé.
- Vérifier avec un scan externe que 8080/8096 ne répond pas.

## Pour les agents

- compose.yaml ports: 8096:8080 and 5446:5432.
- docker inspect: HostIp empty, published on 0.0.0.0 and [::].
- No Nginx config in repo.
