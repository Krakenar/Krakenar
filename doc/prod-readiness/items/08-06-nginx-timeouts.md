# 08-06 — Timeouts et taille max Nginx

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxy connection/read/send timeouts and client body limits are appropriate for the API.

## Lecture

Nginx doit couper les requêtes trop longues ou trop grosses avant qu’elles n’épuisent l’API. Sans config versionnée, on ne sait pas quels délais et quelle taille max s’appliquent.

## Pistes

- Aligner `client_max_body_size` et les timeouts proxy sur l’API.
- Documenter les valeurs.

## Pour les agents

- Unknown. Need nginx.conf.
