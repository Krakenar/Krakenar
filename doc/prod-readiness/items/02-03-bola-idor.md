# 02-03 — Pas d’accès croisé entre realms ou usagers

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 25 %  
**Statut :** Fail

**Énoncé de la checklist**

> Resource-level authorization prevents cross-tenant / cross-user data access (BOLA/IDOR).

## Lecture

Les écritures vérifient que la ressource appartient au realm courant. Les lectures, elles, ne passent pas par le service de permissions : un appelant authentifié peut lire n’importe quel usager, session ou expéditeur du realm choisi. L’en-tête `X-Realm` est fourni par le client. L’en-tête `X-Subject` permet d’usurper un usager sans contrôle d’impersonation. Pour une API d’administration plateforme, ce modèle est trop ouvert.

## Pistes

- Appliquer `IPermissionService` aussi aux lectures, ou un filtre d’appartenance systématique.
- Lier le realm au jeton / à la clé API, au lieu de faire confiance à `X-Realm` seul.
- Exiger une permission explicite pour `X-Subject`.
- Ajouter des tests HTTP : usager A ne lit pas les données du realm B.

## Pour les agents

- Realm comes from header `X-Realm` in `ResolveRealm.cs` after authentication.
- Query handlers generally do not call `IPermissionService`.
- `ResolveSubject.cs` allows any authenticated caller to set a subject.
- Writes compare `entity.RealmId` to `ApplicationContext.RealmId` in `PermissionService`.
- Highest-priority authz gap with 02-04.
