# 03-08 — Versionnement d’API

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 20 %  
**Statut :** Fail

**Énoncé de la checklist**

> Breaking contract changes have a versioning and consumer migration plan.

## Lecture

`GET /api` annonce la version 3.0.0, et Swagger peut afficher un document majeur. Les routes restent `/api/users` sans préfixe de version. Il n’y a ni plan de migration, ni journal des changements de contrat. Un client v2 n’a pas de chemin officiel vers v3.

## Pistes

- Choisir une stratégie : URL `/v3`, en-tête, ou politique « un seul contrat supporté » écrite.
- Publier un changelog des ruptures.
- Versionner le client NuGet avec la même règle.

## Pour les agents

- Routes are unversioned.
- Admin Version default 3.0.0; Swagger doc name `v{Major}` when enabled.
- No Asp.Versioning package usage found.
- No consumer migration plan in README.
