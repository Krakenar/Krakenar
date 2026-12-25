# 09-08 — Traces et tableaux de bord

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P2  
**Note :** 35 %  
**Statut :** Partial

**Énoncé de la checklist**

> Distributed traces and dashboards span API-to-PostgreSQL/downstream calls.

## Lecture

Le code sait produire des traces ASP.NET, HTTP, EF et Npgsql, et l’outbox peut porter le contexte de trace. Cela ne s’active que si OTLP est configuré. Aucun tableau de bord n’est versionné. C’est une amélioration P2, déjà à moitié construite côté code.

## Pistes

- Activer OTLP en production.
- Créer un dashboard API → SQL → fournisseurs.
- Vérifier qu’une requête lente se suit de bout en bout.

## Pour les agents

- Tracing includes AspNetCore, HttpClient, EFCore, Npgsql, KrakenarActivity.
- AddTelemetry migration stores TraceParent/TraceState on outbox.
- No Grafana/dashboard JSON in repo.
