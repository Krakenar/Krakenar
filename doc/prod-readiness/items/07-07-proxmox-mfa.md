# 07-07 — MFA et comptes Proxmox

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxmox administrator MFA, least-privilege accounts, and auditability are configured.

## Lecture

L’administration Proxmox devrait exiger un second facteur, des comptes séparés, et des journaux. Aucune preuve n’est dans le dépôt. Un mot de passe unique partagé sur l’hyperviseur compromet toutes les VM.

## Pistes

- Activer MFA sur les comptes admin Proxmox.
- Éviter le compte root partagé au quotidien.
- Conserver les journaux d’authentification.

## Pour les agents

- Unknown host item. Need Proxmox realm/MFA/audit evidence.
