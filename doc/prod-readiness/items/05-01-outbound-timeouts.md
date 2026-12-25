# 05-01 — Timeouts vers les dépendances

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P0  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> Every required outbound HTTP/DB dependency has finite timeouts and failure handling.

## Lecture

Les échecs d’envoi de messages sont bien traités : le message passe en Failed, le worker continue. Les délais, eux, ne sont pas fixés par l’application. SMTP, HTTP et SQL s’appuient sur des défauts parfois longs. Une dépendance muette peut bloquer un worker ou une requête plus longtemps que souhaitable.

## Pistes

- Définir un timeout court et explicite pour SMTP, SendGrid, Mailgun, Twilio et SQL.
- Faire échouer vite, journaliser, et laisser le message en Failed.
- Tester un fournisseur qui ne répond pas.

## Pour les agents

- MessageClient throws MessageSendingException on non-success; processor marks Failed.
- SmtpProviderClient has no Timeout.
- HttpClient timeout not configured.
- Npgsql command timeout not configured.
- Failure handling exists; finite application timeouts do not.
