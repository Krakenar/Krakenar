# 09-03 — Alertes sauvegarde, disque, TLS, 5xx

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Alerts exist for failed backups, disk exhaustion, TLS expiry, and sustained HTTP 5xx errors.

## Lecture

Quatre alertes minimales : sauvegarde ratée, disque presque plein, certificat bientôt expiré, trop d’erreurs 5xx. OpenTelemetry peut aider pour les 5xx seulement s’il est branché. Aucune règle d’alerte n’est dans le dépôt.

## Pistes

- Créer ces quatre alertes et les tester.
- Nommer le destinataire.
- Ne pas compter sur un e-mail que personne ne lit.

## Pour les agents

- Unknown. OTEL metrics exist only if OtlpEndpoint is set; appsettings has ServiceName only.
