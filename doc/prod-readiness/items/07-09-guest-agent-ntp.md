# 07-09 — Guest agent, NTP, démarrage VM

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> QEMU Guest Agent, NTP/time synchronization, automatic VM start, and capacity alerts are configured.

## Lecture

L’agent invité, l’heure juste et le redémarrage automatique des VM évitent des pannes bêtes : horodatages faux, VM éteinte après un reboot d’hôte, disque plein invisible. Aucune de ces cases n’est prouvée.

## Pistes

- Installer qemu-guest-agent sur les deux VM.
- Vérifier NTP/chrony.
- Activer le start on boot et des alertes capacité.

## Pour les agents

- Unknown host item.
