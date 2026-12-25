# 01-06 — Nullable et analyseurs

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P1  
**Note :** 80 %  
**Statut :** Partial

**Énoncé de la checklist**

> Nullable reference types and relevant .NET analyzers are enabled; material warnings are resolved.

## Lecture

Les types nullable sont activés partout, et les avertissements sont traités comme des erreurs. Le build Release local est propre. Les analyseurs .NET ne sont pas explicitement poussés au niveau recommandé le plus strict, et il n’y a pas de `Directory.Build.props` commun. Le socle est bon ; il reste à homogénéiser et à documenter le niveau d’analyse.

## Pistes

- Centraliser `Nullable`, `TreatWarningsAsErrors` et `AnalysisLevel` dans `Directory.Build.props`.
- Activer `AnalysisLevel` latest-recommended et corriger les nouveaux avertissements.
- Garder la CI en warnings-as-errors.

## Pour les agents

- Every backend csproj has `<Nullable>enable</Nullable>` and `TreatWarningsAsErrors` for Debug/Release AnyCPU.
- No `AnalysisLevel`, `EnableNETAnalyzers`, or `Directory.Build.props`.
- Local Release build: 0 warnings.
- A shared props file is the smallest durable fix.
