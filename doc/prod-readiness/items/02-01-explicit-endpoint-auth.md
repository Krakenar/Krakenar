# 02-01 — Accès déclaré sur chaque endpoint

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> All endpoints explicitly declare their access requirements; public endpoints are intentional.

## Lecture

La plupart des contrôleurs d’administration portent `[Authorize]`. Il n’existe pas de politique globale « tout est fermé par défaut ». Les routes publiques — jeton, connexion, contenu publié, santé, admin SPA — sont ouvertes simplement parce qu’elles n’ont pas d’attribut. Un oubli futur ouvrirait une API sans que personne ne l’ait décidé.

## Pistes

- Ajouter une `FallbackPolicy` qui exige un utilisateur authentifié.
- Marquer explicitement `[AllowAnonymous]` sur les routes vraiment publiques.
- Documenter pourquoi le contenu publié, `/health` et `/admin` sont publics.
- Ajouter un test qui échoue si un contrôleur n’a ni Authorize ni AllowAnonymous.

## Pour les agents

- No `FallbackPolicy` in `AddKrakenarAuthorization`.
- Public by omission: `PublishedContentController`, `AccountController`, `IndexController`, `AdminController`, `/health`, static files, Swagger when enabled.
- Most other controllers have `[Authorize]`.
- Implement deny-by-default, then add HTTP tests.
