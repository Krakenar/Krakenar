# 11-04 — Scan réseau externe

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> External network scan confirms that SSH, PostgreSQL, Kestrel, and Proxmox admin ports are not publicly reachable.

## Lecture

Seul un scan depuis l’extérieur confirme que SSH, 5432, Kestrel et l’admin Proxmox ne sont pas publics. Le Compose local montre au contraire des ports publiés largement, ce qui serait un échec si c’était la prod. Aucun rapport de scan n’est fourni.

## Pistes

- Scanner IPv4 et IPv6 depuis un hôte externe.
- Joindre le rapport au dossier de release.
- Corriger tout port inattendu avant GO.

## Pour les agents

- Unknown for production.
- Do not scan hosts unless the user provides the environment and requests it.
