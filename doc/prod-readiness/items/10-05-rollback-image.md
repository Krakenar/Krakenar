# 10-05 — Image précédente conservée

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P0  
**Note :** 5 %  
**Statut :** Fail

**Énoncé de la checklist**

> Previous working container image and deployment configuration are retained for rollback.

## Lecture

Sans tag ni digest, et avec un workflow Docker cassé, on ne peut pas garantir qu’une image précédente est conservée et redéployable. Le rollback d’application commence par « relancer exactement l’image d’hier ».

## Pistes

- Conserver au moins N images taguées.
- Garder le Compose/manifeste de la release précédente.
- Répéter un rollback d’image.

## Pour les agents

- No retention policy documented.
- publish-docker path is stale.
- See 06-05.
