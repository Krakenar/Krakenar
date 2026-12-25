# 12-10 — Approbation exploitation / astreinte

**Section :** 12. Final go / no-go sign-off  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> Operations / on-call approval

## Lecture

L’exploitation n’a pas signé. Sans astreinte capable de superviser, sauvegarder et revenir en arrière, un GO serait prématuré.

## Pistes

- Faire valider par l’ops : monitoring, sauvegardes, accès, rollback.

## Pour les agents

- Human sign-off; do not fabricate approval.
