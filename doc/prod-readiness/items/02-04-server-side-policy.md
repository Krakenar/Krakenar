# 02-04 — Politique serveur pour les opérations privilégiées

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 30 %  
**Statut :** Fail

**Énoncé de la checklist**

> Privileged operations enforce server-side policy; client-provided user IDs and roles are never trusted.

## Lecture

Les commandes d’écriture appellent bien un service de permissions côté serveur. Ce service autorise presque tout dès que l’appelant n’est pas un principal de realm : les rôles des usagers et des JWT ne sont pas consultés. Un compte plateforme authentifié peut réinitialiser le mot de passe d’un autre usager, lui assigner un rôle, ou créer un jeton avec le sujet et les claims de son choix.

## Pistes

- Introduire un vrai contrôle de rôles / permissions, pas seulement « plateforme vs realm ».
- Ne jamais faire confiance à un ID client sans vérifier le droit de l’appelant sur cette ressource.
- Restreindre `POST api/tokens` : sujet, claims et secret doivent être bornés.
- Les commandes doivent rester sûres même si un contrôleur oublie `[Authorize]`.

## Pour les agents

- `PermissionService.IsAllowedAsync` returns true for listed actions without reading roles.
- Realm-scoped principals are denied on writes.
- `ResetUserPassword` does not require the current password.
- `CreateTokenPayload` accepts arbitrary Subject, Claims, and optional Secret.
- HTTP `[Authorize]` is currently the main gate for admin writes.
