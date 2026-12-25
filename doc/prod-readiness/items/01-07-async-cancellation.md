# 01-07 — Pas d’attente bloquante ; jeton d’annulation

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P1  
**Note :** 75 %  
**Statut :** Partial

**Énoncé de la checklist**

> No blocking `.Result` / `.Wait()` in request paths; async I/O propagates `CancellationToken` as appropriate.

## Lecture

Le code de production n’utilise pas `.Result` ni `.Wait()`. Les contrôleurs propagent en général le jeton d’annulation de la requête. Quelques middlewares appellent encore la base ou les services sans ce jeton : résolution du realm, renouvellement de session, lecture d’utilisateur. Si le client abandonne, le serveur peut continuer un travail inutile.

## Pistes

- Passer `HttpContext.RequestAborted` à `ResolveRealm`, `ResolveSubject` et `RenewSession`.
- Vérifier les handlers d’authentification Bearer et Session.
- Ajouter une règle d’analyse ou un test qui interdit `.Result` / `.Wait()` dans `backend/src`.

## Pour les agents

- No production `.Result` / `.Wait()` / `GetAwaiter().GetResult()` in `backend/src`.
- Gaps: `ResolveRealm.cs` calls `ResolveAsync(value)` without CT; `RenewSession` and some auth reads drop cancellation.
- Controllers generally accept `CancellationToken`.
- Do not change Core domain type sealing rules while fixing middleware signatures.
