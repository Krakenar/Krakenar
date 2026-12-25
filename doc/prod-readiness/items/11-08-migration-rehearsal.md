# 11-08 — Migration et rollback répétés

**Section :** 11. Testing and release validation  
**Priorité :** P1  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Data migration and rollback procedures were exercised on staging or a realistic test environment.

## Lecture

Les tests appliquent les migrations sur des bases vides. Ce n’est pas un exercice de migration sur des données réalistes, ni un rollback. Il faut répéter la procédure de release, y compris le retour arrière, avant la production.

## Pistes

- Copier un jeu de données anonymisé en staging.
- Migrer, vérifier, puis exercer le rollback ou le roll-forward.
- Consigner le temps et les problèmes.

## Pour les agents

- Integration tests MigrateAsync on empty DBs.
- README only documents dotnet ef commands.
- No staging rehearsal notes.
