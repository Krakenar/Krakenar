# 03-05 — Schéma d’erreur documenté

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 55 %  
**Statut :** Partial

**Énoncé de la checklist**

> API error payloads use a documented schema (for example, RFC 9457 Problem Details).

## Lecture

Les erreurs applicatives utilisent Problem Details, avec un bloc `error` (code, message, données). Le client C# sait le lire. Le schéma n’est pas documenté dans le README, le champ `type` est souvent vide, et certaines 401/404 ne suivent pas ce format. Un consommateur externe ne peut pas s’y fier sans lire le code.

## Pistes

- Documenter le JSON d’erreur dans le README ou l’OpenAPI.
- Uniformiser 401 middleware, 404 contenu publié, et 500.
- Renseigner `type` de façon stable.

## Pour les agents

- `AddProblemDetails()` and `CreateProblemDetails` add extension `error`.
- RFC 9457 `type` is typically null.
- README files are one-line blurbs.
- Client `ProblemDetails` record exists and is unit-tested.
