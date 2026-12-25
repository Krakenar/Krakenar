# 04-06 — RPO et RTO documentés

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Recovery point objective (RPO) and recovery time objective (RTO) are documented and achievable.

## Lecture

Le RPO dit combien de données on accepte de perdre. Le RTO dit en combien de temps le service doit revenir. Rien de cela n’est écrit. Sans chiffres, on ne peut pas juger si les sauvegardes et le rebuild de VM sont assez rapides.

## Pistes

- Fixer par exemple RPO 24 h ou 15 min, et RTO 4 h, selon le besoin métier.
- Vérifier que la procédure réelle tient ces délais, chronomètre en main.
- Publier ces objectifs dans le runbook de reprise.

## Pour les agents

- No RPO/RTO in README, docs, or checklist fill-in.
- Keep Unknown until documented and rehearsed.
