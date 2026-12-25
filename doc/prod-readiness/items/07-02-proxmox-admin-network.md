# 07-02 — Admin Proxmox et SSH restreints

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Proxmox administration and SSH are accessible only via trusted management networks or VPN.

## Lecture

Rien dans le dépôt ne montre que l’interface Proxmox ou SSH n’est joignable que depuis un réseau d’admin ou un VPN. Si ces ports sont ouverts sur Internet, c’est un risque critique. Il faut une preuve réseau, pas une intention.

## Pistes

- Placer Proxmox et SSH derrière VPN ou VLAN d’administration.
- Vérifier depuis l’extérieur que les ports d’admin ne répondent pas.

## Pour les agents

- Unknown host item. Need firewall rules and external scan.
- Do not attempt to scan third-party hosts unless the user provides the environment and asks.
