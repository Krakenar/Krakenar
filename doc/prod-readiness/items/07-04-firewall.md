# 07-04 — Pare-feu restrictif vérifié

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> A restrictive firewall policy is enforced and externally verified; Docker port-publishing behaviour is explicitly tested.

## Lecture

Aucune politique pare-feu n’est versionnée. Docker peut ouvrir un port même si l’on croit le pare-feu fermé. Le Compose local publie déjà des ports sur toutes les interfaces, ce qui illustre le risque. Il faut une politique, puis un test externe, y compris sur le comportement Docker.

## Pistes

- Définir nftables/ufw : seulement 443 (et 80 pour ACME/redirect) en public.
- Tester que Docker ne contourne pas la politique.
- Scanner depuis un hôte externe.

## Pour les agents

- No firewall scripts in repo.
- Local compose publishes 8096 and 5446 on all interfaces — negative evidence for the sample deployment file.
- External verification still required for production hosts.
