# 10-06 — Stratégie de schéma

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P0  
**Note :** 20 %  
**Statut :** Fail

**Énoncé de la checklist**

> A DB schema migration rollback / roll-forward strategy is documented; never assume dropping columns is instantly reversible.

## Lecture

Les migrations EF ont souvent une méthode `Down`, mais supprimer une colonne n’est pas toujours réversible sans perte. Aucune stratégie n’est écrite : quand revenir en arrière, quand corriger en avant, comment protéger les données. Le démarrage automatique des migrations rend un retour d’image plus délicat.

## Pistes

- Préférer le roll-forward pour les changements destructeurs.
- Sauvegarder avant migration.
- Documenter la compatibilité image N / schéma N+1.

## Pour les agents

- EF migrations include Down methods.
- No written rollback/roll-forward strategy.
- Auto-migrate on startup is default.
