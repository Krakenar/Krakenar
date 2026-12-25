# 08-05 — Forwarded headers de bout en bout

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P0  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Trusted proxy addresses and `X-Forwarded-*` handling are configured correctly end-to-end.

## Lecture

Côté application, les en-têtes forwarded sont lus sans liste de proxies de confiance. Côté Nginx, aucune config n’est versionnée. Les deux bouts doivent être d’accord : Nginx écrase les en-têtes, l’API ne fait confiance qu’à Nginx. Aujourd’hui, ce contrat n’est pas en place dans le dépôt.

## Pistes

- Nginx : `proxy_set_header X-Forwarded-Proto $scheme` et For/Host.
- API : KnownProxies = adresse de Nginx.
- Tester HTTPS et IP client derrière le proxy.

## Pour les agents

- See 03-04 for application gap.
- No Nginx forwarded-header config in repo.
