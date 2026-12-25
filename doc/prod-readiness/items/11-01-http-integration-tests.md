# 11-01 — Tests d’intégration HTTP

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 30 %  
**Statut :** Fail

**Énoncé de la checklist**

> Integration tests exercise actual HTTP middleware, authorization, and PostgreSQL access.

## Lecture

Les tests d’intégration parlent vraiment à PostgreSQL, et ils passent en local. Ils n’empruntent pas le pipeline HTTP : pas de contrôleurs, pas de middleware, pas d’authentification réelle. On peut donc avoir une API mal protégée alors que les services métier sont justes. La CI ne lance même pas ces tests base.

## Pistes

- Ajouter un projet de tests HTTP avec WebApplicationFactory.
- Garder les tests PostgreSQL actuels.
- Faire tourner les deux en CI.

## Pour les agents

- IntegrationTests hit PostgreSQL via services; 395 passed locally.
- Skill write-integration-tests says do not include Web/Host/HTTP.
- No WebApplicationFactory.
- CI runs unit tests only.
