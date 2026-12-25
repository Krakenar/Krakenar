# 02-02 — Validation complète des jetons

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 45 %  
**Statut :** Fail

**Énoncé de la checklist**

> Authentication tokens are validated for issuer, audience, signature, expiry, and relevant scopes/claims.

## Lecture

La signature et l’expiration des JWT sont vérifiées, et des tests unitaires couvrent les jetons falsifiés. L’émetteur (`issuer`) et l’audience ne sont contrôlés que si l’appelant les fournit, ce que le flux d’accès ne fait pas. Un jeton d’accès n’est pas rechargé depuis la base : un utilisateur désactivé peut rester accepté jusqu’à expiration. Les rôles du jeton ne servent pas à l’autorisation.

## Pistes

- Toujours émettre et valider `iss` et `aud` pour les jetons d’accès.
- Exiger `exp` (`RequireExpirationTime`).
- Recharger l’utilisateur ou la session à chaque requête Bearer, ou raccourcir fortement la durée de vie et révoquer.
- Lier la clé de signature au realm avant `UseAuthentication`, ou valider le jeton après résolution du realm.

## Pour les agents

- `TokenManager.ValidateAsync` sets `ValidateIssuer`/`ValidateAudience` only when lists are non-empty.
- `OpenAuthenticationService.GetUserAsync` validates type, reconstructs `UserDto` from claims, does not reload the user.
- `Startup.cs` runs authentication before `ResolveRealm`, so realm signing keys are not available at bearer validation.
- Unit tests exist in `TokenManagerTests.cs` for signature, expiry, nbf, tamper.
