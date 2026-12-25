# 06-09 — Volumes persistants sauvegardés

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 25 %  
**Statut :** Fail

**Énoncé de la checklist**

> Persistent files are stored in explicit, backed-up volumes; ephemeral container storage contains no critical data.

## Lecture

Les données critiques sont censées vivre dans PostgreSQL, pas dans le conteneur API. Compose déclare un volume pour Postgres, mais ce volume n’est pas montré comme sauvegardé. La topologie cible a la base sur une autre VM ; ce Compose colocale API et base pour le développement.

## Pistes

- En prod, PostgreSQL sur VM dédiée avec sauvegardes propres.
- Ne rien stocker d’important dans le système de fichiers éphémère de l’API.
- Sauvegarder tout volume restant.

## Pour les agents

- API container has no volume.
- postgres_data volume exists without backup evidence.
- Checklist target: PostgreSQL on a separate Debian VM.
