# 10-04 — Documentation de reprise

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> Recovery documentation includes secrets/keys, DNS, Nginx, VM provisioning, DB restore, and application redeployment.

## Lecture

Le README du dépôt est une phrase. Il n’y a pas de runbook pour reconstruire les VM, remettre DNS et Nginx, restaurer la base, réinjecter les clés, et redéployer l’API. En crise, personne ne devrait improviser ces étapes.

## Pistes

- Écrire un runbook pas à pas dans `doc/`.
- Inclure où vivent les secrets, sans y coller les valeurs.
- Faire relire le runbook par quelqu’un qui n’a pas construit l’infra.

## Pour les agents

- Root README and backend README are one-line product blurbs.
- No recovery runbook in doc/ besides ADRs.
