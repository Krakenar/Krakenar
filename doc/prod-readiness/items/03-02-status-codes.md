# 03-02 — Codes HTTP corrects

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P0  
**Note :** 60 %  
**Statut :** Partial

**Énoncé de la checklist**

> Correct HTTP status codes are used for validation, authentication, authorization, conflicts, missing resources, and server errors.

## Lecture

Les cas principaux sont mappés : 400 validation, 401 non authentifié, 403 interdit, 404 introuvable, 409 conflit, 422 domaine. Certaines erreurs techniques, comme un conflit de version ou une violation d’unicité base, peuvent encore devenir des 500. Aucun test HTTP ne vérifie ces codes sur le vrai pipeline.

## Pistes

- Mapper `DbUpdateException` d’unicité et `InvalidStreamVersionException` vers 409.
- Vérifier les 401 du middleware d’authentification.
- Ajouter des tests HTTP pour 400/401/403/404/409/500.

## Pour les agents

- Mapping lives in `ErrorExtensions.GetStatusCode`.
- Unmapped: TooManyResultsException, InvalidStreamVersionException, some DbUpdateException paths.
- PublishedContentController returns empty `NotFound()` instead of Problem Details.
- Client unit tests stub status codes; they do not hit the API.
