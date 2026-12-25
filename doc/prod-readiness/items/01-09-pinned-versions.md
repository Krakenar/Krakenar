# 01-09 — Versions reproductibles

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P1  
**Note :** 45 %  
**Statut :** Fail

**Énoncé de la checklist**

> Libraries, SDKs, build tooling, and container images have pinned or otherwise reproducible versions.

## Lecture

Les paquets NuGet ont des versions exactes, ce qui est une bonne base. Il n’y a pas de fichier de verrouillage NuGet. Les images Docker, le SDK CI (`10.x`) et Node (`24.x`) restent flottants. Compose utilise `postgres` sans tag. Deux builds à quelques jours d’intervalle peuvent donc produire des binaires différents.

## Pistes

- Activer `RestorePackagesWithLockFile` et committer `packages.lock.json`.
- Épingler les images par digest.
- Figer SDK et Node dans les workflows, ou au minimum la version mineure.
- Taguer PostgreSQL (`postgres:16` ou la version d’exploitation réelle).

## Pour les agents

- NuGet PackageReference versions are exact; no lock file.
- Frontend has `package-lock.json` but `package.json` uses many `^` ranges.
- CI: `dotnet-version: 10.x`, `node-version: 24.x`.
- `compose.yaml` image is untagged `postgres`.
- Pre-release packages exist (OpenTelemetry beta/rc, VS container tools preview).
