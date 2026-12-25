# 05-02 — Retries non aveugles

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P0  
**Note :** 70 %  
**Statut :** Partial

**Énoncé de la checklist**

> Retry policies do not blindly replay non-idempotent requests; exponential backoff and jitter are considered.

## Lecture

Les clients SMTP et HTTP n’essaient pas automatiquement de renvoyer un message, ce qui évite les doublons. L’outbox d’événements, elle, réessaie avec un backoff exponentiel, mais sans jitter, et sans plafond d’essais si le TTL est vide. Deux workers peuvent se synchroniser et retaper ensemble.

## Pistes

- Garder l’absence de retry automatique sur les envois non idempotents, ou les rendre idempotents d’abord.
- Ajouter du jitter à l’outbox et un MaximumAttempts.
- Documenter quand un opérateur peut relancer un message Failed.

## Pour les agents

- SendGrid/Mailgun/Twilio/SMTP do not retry.
- Top-level Retry Algorithm None is unused by message clients.
- Outbox retry: Exponential, RandomVariation 0, MaximumAttempts null, TTL default null.
- Score reflects good provider behaviour and incomplete outbox policy.
