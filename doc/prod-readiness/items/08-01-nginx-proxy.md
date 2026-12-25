# 08-01 — Nginx devant l’API

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Nginx proxies to the intended local API port and does not expose Kestrel directly.

## Lecture

Aucun fichier Nginx n’est dans le dépôt. On ne peut pas voir si Nginx relaie vers le bon port local, ni si Kestrel est joignable directement. En production, le public doit parler à Nginx, pas à l’application.

## Pistes

- Versionner la config Nginx.
- Proxy_pass vers 127.0.0.1:8080.
- Vérifier que le port Kestrel n’est pas public.

## Pour les agents

- No nginx config files in repo.
- Unknown until host config is provided.
