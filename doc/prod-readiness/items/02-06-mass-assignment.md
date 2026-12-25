# 02-06 — Pas d’affectation de masse

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 90 %  
**Statut :** Pass

**Énoncé de la checklist**

> Write DTOs prevent overposting / mass assignment of internal or privileged properties.

## Lecture

Les écritures passent par des payloads dédiés, pas par les entités. On ne peut pas, via le JSON d’un usager, forcer l’identifiant, le drapeau désactivé ou les rôles. Les propriétés inconnues sont ignorées, ce qui est le comportement habituel. Le risque restant est surtout `CreateToken`, qui accepte volontairement des claims privilégiés.

## Pistes

- Conserver les payloads dédiés ; ne jamais binder une entité EF.
- Restreindre les claims et le secret de `CreateTokenPayload`.
- Optionnel : rejeter les propriétés JSON inconnues pour détecter les clients trop bavards.

## Pour les agents

- Write models are dedicated payloads such as `CreateOrReplaceUserPayload` / `UpdateUserPayload`.
- System.Text.Json ignores unmapped properties by default.
- Residual risk is privileged token minting, tracked also under 02-04.
- Score 90%: control is in place with a narrow residual.
