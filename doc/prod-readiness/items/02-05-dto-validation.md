# 02-05 — Validation des DTO d’entrée

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 70 %  
**Statut :** Partial

**Énoncé de la checklist**

> Input DTOs are validated for required fields, size/range limits, formats, and permitted values.

## Lecture

Le domaine valide beaucoup d’entrées avec FluentValidation : usagers, recherches, champs, sessions. Les recherches ont des plafonds utiles. Les charges d’authentification sont plus légères : souvent seulement « non vide », sans longueur maximale. Les lectures par nom unique ne sont pas toutes bornées. La validation existe, elle n’est pas encore complète sur les portes d’entrée sensibles.

## Pistes

- Ajouter des longueurs maximales sur identifiants, mots de passe et jetons d’entrée.
- Contraindre `CreateToken` : durée de vie, algorithme, audience, issuer.
- Valider les paramètres de route trop longs.
- Couvrir ces cas par des tests HTTP 400.

## Pour les agents

- Many validators live under `backend/src/Krakenar.Core/`.
- `SearchValidator` caps ids, sort, limit, offset.
- Auth payloads such as `AuthenticateUserValidator` / `SignInAccountPayload` are mostly NotEmpty.
- `CreateTokenValidator` does not require lifetime or constrain algorithm.
- Controllers rely on FluentValidation in handlers, not DataAnnotations.
