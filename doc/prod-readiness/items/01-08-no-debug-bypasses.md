# 01-08 — Pas de contournements temporaires

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P1  
**Note :** 70 %  
**Statut :** Partial

**Énoncé de la checklist**

> No temporary bypasses, debug endpoints, undocumented feature flags, or unfinished critical TODOs.

## Lecture

Il n’y a pas de TODO critique dans le code backend. Swagger, l’authentification Basic et le détail des erreurs sont des drapeaux, éteints par défaut en configuration de base. Ils peuvent toutefois être rallumés en production par variable d’environnement, sans garde liée à l’environnement. Compose local force aussi Development.

## Pistes

- Interdire `EnableSwagger`, `EnableBasicAuthentication` et `ExposeErrorDetail` quand `ASPNETCORE_ENVIRONMENT=Production`.
- Documenter chaque drapeau Admin dans le README d’exploitation.
- Ne pas déployer `compose.yaml` tel quel : il fixe Development.

## Pour les agents

- No TODO/FIXME/HACK/NotImplementedException found in backend source.
- Flags live in `AdminSettings`: EnableSwagger, EnableBasicAuthentication, ExposeErrorDetail; env overrides `ADMIN_ENABLE_*`.
- `Startup.cs` does not branch on `IHostEnvironment` for those flags.
- `compose.yaml` sets `ASPNETCORE_Environment: Development`.
