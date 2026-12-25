# 04-05 — Sauvegardes PostgreSQL et restore

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Automated, application-consistent PostgreSQL backups run; a restore test has succeeded.

## Lecture

Aucune sauvegarde, aucun script, aucun compte-rendu de restauration n’est présent. Un volume Docker local n’est pas une sauvegarde. Sans test de restore, on ne sait pas si l’on peut récupérer les usagers, realms et contenus après une panne.

## Pistes

- Planifier `pg_dump` ou une sauvegarde physique cohérente, hors de la VM.
- Restaurer périodiquement dans un environnement isolé et vérifier l’API.
- Alerter si une sauvegarde échoue.

## Pour les agents

- No backup scripts or restore notes in repo.
- Compose volume `postgres_data` is local persistence only.
- Unknown until ops provides job logs and a successful restore record.
