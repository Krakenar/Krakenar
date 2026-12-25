# 10-01 — Sauvegardes VM hors hôte

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxmox VM backups are stored independently of the physical host.

## Lecture

Si les sauvegardes restent sur le même serveur physique que les VM, un incendie, un vol ou une panne disque emporte tout. Il faut une copie ailleurs. Le dépôt ne le prouve pas.

## Pistes

- Sauvegarder les VM vers un stockage hors hôte.
- Vérifier qu’une restauration VM fonctionne.

## Pour les agents

- Unknown. Need Proxmox backup job target evidence.
