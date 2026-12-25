# 07-01 — Proxmox et Debian à jour

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxmox and both Debian VMs run supported releases with security patches applied.

## Lecture

Le dépôt ne contient aucune information sur les versions Proxmox ou Debian, ni sur les correctifs. Ce contrôle se vérifie sur les machines, pas dans le code. Sans `os-release` et sans historique de mises à jour, la note reste à zéro.

## Pistes

- Noter les versions supportées de Proxmox et Debian.
- Appliquer les correctifs de sécurité et conserver la preuve (`apt list --upgradable`, date).
- Planifier les redémarrages noyau.

## Pour les agents

- Host item. No Proxmox/Debian docs or scripts in repo.
- Required evidence: /etc/os-release, patch status on Proxmox + Web VM + DB VM.
