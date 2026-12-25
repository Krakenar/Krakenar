# 02-09 — HTTPS et cookies

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 50 %  
**Statut :** Partial

**Énoncé de la checklist**

> HTTPS is enforced externally; cookies, if any, have appropriate `Secure`, `HttpOnly`, and `SameSite` settings.

## Lecture

L’application redirige vers HTTPS et les cookies de session / refresh ont de bons défauts : Secure, SameSite Strict, HttpOnly pour le refresh. Il n’y a pas de HSTS. Les en-têtes forwarded ne sont pas limités à un proxy de confiance, donc le schéma HTTPS peut être mal interprété. Les drapeaux Secure/HttpOnly du refresh restent configurables à false.

## Pistes

- Activer HSTS derrière Nginx en production.
- Configurer `KnownProxies` / `KnownNetworks` pour le proxy réel.
- Interdire `Secure: false` hors Development.
- Vérifier TLS au niveau Nginx ; l’application seule ne suffit pas.

## Pour les agents

- `UseHttpsRedirection()` is enabled.
- Session cookie: SecurePolicy Always, SameSite from config default Strict.
- Refresh defaults: HttpOnly true, Secure true, SameSite Strict.
- No `UseHsts`. Forwarded headers lack KnownProxies.
- External HTTPS enforcement remains unproven without Nginx/TLS evidence.
