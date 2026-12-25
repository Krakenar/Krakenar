# 07-05 — Seuls les ports publics nécessaires

**Section :** 7. Debian and Proxmox hardening  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Public access is restricted to necessary services (typically TCP 443 and optional TCP 80 for redirects/ACME).

## Lecture

La cible est simple : depuis Internet, seulement HTTPS, éventuellement HTTP pour rediriger ou renouveler le certificat. Le dépôt ne prouve pas cette exposition. Kestrel, PostgreSQL, SSH et Proxmox doivent rester privés.

## Pistes

- Publier uniquement 443, et 80 si besoin.
- Fermer tout le reste côté Internet.
- Joindre le résultat d’un scan au dossier de release.

## Pour les agents

- Unknown host item.
- See also 06-03, 08-01, 11-04.
