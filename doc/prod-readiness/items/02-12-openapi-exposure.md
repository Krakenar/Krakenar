# 02-12 — Exposition Swagger et admin

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P1  
**Note :** 45 %  
**Statut :** Fail

**Énoncé de la checklist**

> OpenAPI/Swagger and administrative endpoints have an explicit production exposure policy.

## Lecture

Swagger est éteint par défaut et allumé en Development. Ce n’est pas verrouillé sur l’environnement Production : un drapeau suffit à le rouvrir, sans authentification. L’interface d’admin est toujours mappée. `/health` est public, ce qui est courant, mais doit rester pauvre en détails. Il manque une politique écrite : qui peut voir quoi en production.

## Pistes

- Forcer Swagger off en Production, même si le drapeau est vrai.
- Protéger `/admin` ou le servir uniquement derrière un accès restreint.
- Écrire la politique d’exposition dans le runbook.

## Pour les agents

- Swagger gated by `AdminSettings.EnableSwagger`, default false, Development true.
- When enabled, Swagger is unauthenticated.
- Admin SPA route is always mapped in `Startup.cs`.
- `/health` is always mapped and unauthenticated.
