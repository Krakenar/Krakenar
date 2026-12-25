# 03-04 — En-têtes forwarded de confiance

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P0  
**Note :** 15 %  
**Statut :** Fail

**Énoncé de la checklist**

> Forwarded headers are processed only from known/trusted reverse proxies; HTTPS and client IP behaviour is tested behind Nginx.

## Lecture

L’application lit `X-Forwarded-For` et `X-Forwarded-Proto` dès le début du pipeline. Elle ne déclare pas quels proxies ont le droit de les fournir. Derrière Nginx, si la configuration de confiance est incorrecte, l’adresse client et le fait d’être en HTTPS peuvent être faux. Aucun test derrière un proxy n’existe dans le dépôt.

## Pistes

- Renseigner l’adresse ou le réseau du proxy Nginx uniquement.
- Faire poser par Nginx les en-têtes forwarded, et ignorer ceux du client.
- Tester redirection HTTPS et IP client derrière le proxy réel.

## Pour les agents

- `UseForwardedHeaders()` is first in `Startup.cs`.
- Options set XForwardedFor | XForwardedProto only; KnownProxies/KnownNetworks unset.
- ASP.NET Core default trusts loopback; Docker/Nginx peers may not be loopback.
- No Nginx config or forwarded-header tests in repo.
