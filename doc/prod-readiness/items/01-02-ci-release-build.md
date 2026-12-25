# 01-02 — Build Release déterministe en CI

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P0  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> Deterministic release build succeeds in CI (`dotnet build -c Release`).

## Lecture

Le build Release fonctionne en local : la solution compile sans avertissement. La CI des pull requests, elle, lance `dotnet build` sans `-c Release`, donc en Debug. Le job de publication NuGet compile bien en Release, mais ce n’est pas le garde-fou quotidien. Un build Debug peut masquer des écarts de configuration Release.

## Pistes

- Changer `.github/workflows/backend-build.yaml` pour `dotnet build -c Release`.
- Ajouter `ContinuousIntegrationBuild` / restore reproductible si le build doit être déterministe.
- Faire échouer la CI si le build Release échoue, avant tout merge vers `prod` ou `v3`.

## Pour les agents

- Local command on 2026-12-25: `dotnet build Krakenar.slnx -c Release` succeeded with 0 warnings.
- `.github/workflows/backend-build.yaml` runs `dotnet build --no-restore` (Debug).
- `.github/workflows/publish-nuget.yaml` builds Release, but only on GitHub Release / dispatch.
- Fix the PR gate first; do not treat a local green build as CI evidence.
