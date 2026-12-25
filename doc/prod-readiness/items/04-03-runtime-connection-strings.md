# 04-03 — Secrets DB injectés à l’exécution

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> Connection strings and DB credentials are injected securely at runtime.

## Lecture

Le code sait lire la chaîne depuis une variable d’environnement, et la config de base ne contient pas le mot de passe. C’est le bon mécanisme. Il est annulé en pratique par des secrets déjà présents dans Git et dans Compose. L’injection à l’exécution n’est utile que si plus aucun secret n’est versionné.

## Pistes

- Injecter `POSTGRESQLCONNSTR_Krakenar` depuis l’hôte ou un coffre.
- Supprimer les chaînes avec mot de passe des fichiers suivis.
- Vérifier qu’aucun secret n’apparaît dans l’image finale.

## Pour les agents

- `AddKrakenarEntityFrameworkCorePostgreSQL` reads POSTGRESQLCONNSTR_Krakenar then ConnectionStrings:PostgreSQL.
- Host has UserSecretsId.
- Committed strings remain in Development, integration tests, and compose.yaml.
- See also 01-05.
