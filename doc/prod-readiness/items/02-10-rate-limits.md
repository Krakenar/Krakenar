# 02-10 — Limitation de débit

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> Rate limits protect authentication and resource-intensive endpoints; `429` handling is defined.

## Lecture

Aucun limiteur de débit n’est en place. Les routes de connexion, de jeton, de renouvellement de session et de code à usage unique peuvent être appelées sans plafond HTTP. Un attaquant peut tester des mots de passe à grande vitesse. Le code OTP peut avoir un maximum d’essais, mais ce n’est pas une limite de débit globale.

## Pistes

- Ajouter `AddRateLimiter` sur `/api/auth/token`, `/api/sign/in`, sessions et OTP.
- Retourner 429 avec un corps d’erreur documenté et `Retry-After`.
- Journaliser les dépassements sans enregistrer le mot de passe.
- Tester le 429.

## Pour les agents

- No `AddRateLimiter` / `EnableRateLimiting` in the backend.
- Auth endpoints have no lockout or 429 path.
- OTP `MaximumAttempts` is per OTP record, not HTTP rate limiting.
- Implement ASP.NET Core rate limiting and HTTP tests.
