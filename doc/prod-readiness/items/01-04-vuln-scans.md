# 01-04 — Scans de vulnérabilités

**Section :** 1. Build, code quality, and dependencies  
**Priorité :** P0  
**Note :** 30 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Critical and high-severity findings in application and NuGet dependency scans are resolved or risk-accepted.

## Lecture

Un scan NuGet local du jour n’a trouvé aucun paquet vulnérable. Ce n’est pas un processus de release : la CI ne scanne ni les dépendances, ni l’image Docker, ni le frontend. Un résultat ponctuel rassure, mais il ne prouve pas que les failles critiques et hautes sont suivies à chaque publication.

## Pistes

- Ajouter `dotnet list package --vulnerable --include-transitive` à la CI, avec échec sur Critical/High.
- Scanner l’image avec Trivy, Grype ou Docker Scout avant push.
- Ajouter `npm audit` côté frontend.
- Documenter toute acceptation de risque avec propriétaire et date.

## Pour les agents

- Command run: `dotnet list Krakenar.slnx package --vulnerable --include-transitive` — no vulnerable packages reported.
- No CodeQL, Dependabot, Trivy, or image scan workflow exists.
- Local clean scan is not a release gate. Status remains Unknown/Fail until CI records scan results.
- Do not paste advisory payloads that include exploit details beyond package names and severity.
