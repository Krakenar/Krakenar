# 06-11 — Compose versionné et validé

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 35 %  
**Statut :** Fail

**Énoncé de la checklist**

> Docker Compose configuration is version-controlled and validated (`docker compose config`).

## Lecture

`compose.yaml` est bien dans Git, et `docker compose config` accepte le YAML. Le fichier pointe toutefois vers `src/Krakenar/Dockerfile`, qui n’existe plus. Un Compose syntaxiquement valide mais incapable de builder l’API n’est pas un manifeste de production. La CI ne lance pas cette validation.

## Pistes

- Corriger le chemin vers `src/Krakenar.Host/Dockerfile`.
- Ajouter `docker compose config` en CI.
- Séparer Compose de développement et manifeste de production.

## Pour les agents

- compose.yaml is tracked.
- dockerfile: /src/Krakenar/Dockerfile with context ./backend is stale.
- `docker compose config` succeeded locally on 2026-12-25 despite the stale path.
- No CI validation step.
