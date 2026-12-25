# 09-04 — Journaux structurés

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P1  
**Note :** 40 %  
**Statut :** Partial

**Énoncé de la checklist**

> Structured logs include trace/correlation IDs, route, status, and elapsed time without leaking sensitive data.

## Lecture

Par défaut, les journaux ASP.NET sont du texte simple, sans ligne de requête complète. Si OpenTelemetry est configuré, traces et logs peuvent partir vers un collecteur, avec quelques protections : pas de query string, pas de SQL sensible. En production, si l’OTLP est défini, la console est même coupée. Il manque un journal de requête fiable : id, route, statut, durée, sans secrets.

## Pistes

- Ajouter un middleware de request logging avec correlation id.
- Garder la redaction des secrets.
- Ne pas dépendre uniquement d’un collecteur distant.

## Pour les agents

- Default logging is ASP.NET Core console levels.
- Program.cs filters console to None when not Development and OTLP is set.
- OTEL strips url.query and DB statement attributes.
- No Serilog/request logging middleware.
