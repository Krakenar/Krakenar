# 11-02 — Tests 401/403/400/404/409/500

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Tests cover `401`, `403`, resource ownership, `400` validation, `404`, `409`, and unexpected `500` errors.

## Lecture

Les codes d’erreur sont mappés dans le code, et le client sait les désérialiser à partir de réponses simulées. Aucun test n’appelle l’API pour vérifier 401, 403, 400, 404, 409 ou 500. L’appartenance à un realm est testée au niveau service, pas au niveau HTTP. Ce n’est pas la couverture demandée.

## Pistes

- Écrire un test HTTP par code exigé.
- Ajouter un cas « realm A ne voit pas realm B ».
- Forcer une 500 et vérifier l’absence de détails internes.

## Pour les agents

- No HTTP tests for those status codes.
- Service tests cover some ValidationException, EntityNotFoundException, ConflictException, and one PermissionDeniedException.
- Client unit tests stub HttpResponseMessage.
