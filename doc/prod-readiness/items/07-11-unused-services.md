# 07-11 — Services inutiles retirés

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Unneeded packages, daemons, and listening ports are removed or disabled.

## Lecture

Moins il y a de services qui écoutent, moins il y a de portes. Le dépôt ne liste pas les paquets des VM. Il faut un inventaire `ss -tulpn` et retirer ce qui ne sert pas.

## Pistes

- Partir d’une Debian minimale.
- Désactiver les daemons inutiles.
- Revérifier les ports après chaque changement.

## Pour les agents

- Unknown. Need ss -tulpn and package list from hosts.
