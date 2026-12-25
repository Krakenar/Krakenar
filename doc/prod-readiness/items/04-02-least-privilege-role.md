# 04-02 — Rôle PostgreSQL least-privilege

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 5 %  
**Statut :** Fail

**Énoncé de la checklist**

> The API uses a dedicated, least-privilege PostgreSQL role; no application superuser credentials.

## Lecture

Les chaînes de connexion présentes dans le dépôt utilisent le compte `postgres`, qui est superutilisateur. Même si la production utilisait un autre compte, le dépôt ne le montre pas. Un superutilisateur applicatif peut lire, modifier ou détruire toute la base en cas de fuite de la chaîne de connexion.

## Pistes

- Créer un rôle `krakenar_app` avec droits limités au schéma applicatif.
- Réserver le superutilisateur aux migrations opérées, ou un rôle migrateur distinct.
- Retirer `User ID=postgres` des exemples versionnés.

## Pour les agents

- Committed connection strings use User ID=postgres (value omitted).
- No SQL grants or role docs in repo.
- Production role is Unknown, but committed superuser usage is a Fail for the code/config evidence.
- Do not print passwords.
