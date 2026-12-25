# 08-07 — Vhosts et fuite d’infos serveur

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P1  
**Note :** 5 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxy does not accidentally allow arbitrary hostnames or leak server internals.

## Lecture

Un Nginx trop ouvert peut répondre à n’importe quel nom d’hôte, ou afficher sa version. L’application a `AllowedHosts: *`, ce qui n’aide pas. Sans config Nginx, on ne peut pas valider le vhost par défaut ni `server_tokens`.

## Pistes

- N’accepter que le nom public prévu.
- Désactiver `server_tokens`.
- Restreindre `AllowedHosts` en production.

## Pour les agents

- appsettings.json AllowedHosts is *.
- No Nginx config.
