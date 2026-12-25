# 10-09 — Limite d’un seul hôte Proxmox

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Single-host Proxmox availability limitations and accepted downtime are documented.

## Lecture

Un seul serveur Proxmox veut dire qu’une panne matérielle arrête API et base. Ce risque doit être accepté par écrit, avec la durée d’indisponibilité jugée tolérable. Ce n’est pas documenté.

## Pistes

- Écrire l’acceptation du single-host.
- Chiffrer le downtime acceptable.
- Si ce n’est pas acceptable, prévoir un second hôte ou une autre stratégie.

## Pour les agents

- Unknown. Need an explicit ops decision.
