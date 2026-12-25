# 01-10 — Qualité et mises à jour automatisées

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P2  
**Note :** 20 %  
**Statut :** Fail

**Énoncé de la checklist**

> Formatting, static analysis, and dependency update workflows are automated.

## Lecture

Le backend a un `.editorconfig`, le frontend a Prettier et ESLint. Rien de tout cela n’est imposé par la CI. Il n’y a ni Dependabot ni Renovate. Les mises à jour de sécurité dépendent donc d’un geste manuel, facile à oublier.

## Pistes

- Ajouter `dotnet format --verify-no-changes` et le lint frontend à la CI.
- Activer Dependabot ou Renovate pour NuGet, npm, Docker et GitHub Actions.
- Ajouter CodeQL ou un analyseur équivalent.

## Pour les agents

- No `.github/dependabot.yml`.
- backend-build does not run format or analyzers beyond compiler warnings.
- frontend-build runs tests but not lint; it also does not trigger on branch `v3`.
- This is P2: useful after P0/P1, still worth a small workflow PR.
