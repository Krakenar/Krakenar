# 08-04 — Redirection HTTPS et DNS

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P0  
**Note :** 10 %  
**Statut :** Unknown

**Énoncé de la checklist**

> HTTP redirects to HTTPS where applicable; DNS and virtual hosts resolve correctly.

## Lecture

L’application sait rediriger vers HTTPS, mais en production c’est surtout Nginx et le DNS qui doivent le faire. Les noms et vhosts ne sont pas documentés. Une redirection applicative seule ne prouve pas que le site public est correct.

## Pistes

- Configurer la redirection 80 → 443 dans Nginx.
- Vérifier DNS A/AAAA et le vhost.
- Tester depuis l’extérieur.

## Pour les agents

- App has UseHttpsRedirection.
- No DNS/vhost/Nginx evidence. Keep mostly Unknown.
