# 07-03 — SSH par clés

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> SSH uses keys; direct root login and password authentication are disabled where operationally feasible.

## Lecture

La politique SSH n’est pas dans le dépôt. En production, on attend des clés, pas de login root direct, et pas de mot de passe SSH si l’exploitation le permet. Cela se lit dans `sshd_config` sur chaque VM.

## Pistes

- Désactiver `PasswordAuthentication` et `PermitRootLogin`.
- Utiliser des comptes nominatifs avec sudo.
- Conserver un accès break-glass documenté.

## Pour les agents

- Unknown. Need sshd_config evidence from both Debian VMs.
- No SSH hardening files in repo.
