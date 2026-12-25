# 03-06 — Délais et annulation

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 35 %  
**Statut :** Fail

**Énoncé de la checklist**

> Timeouts and cancellation are defined for inbound requests and downstream operations.

## Lecture

Beaucoup d’appels acceptent un jeton d’annulation, ce qui est nécessaire. Les délais, eux, ne sont pas une politique de l’application : HttpClient, SMTP et PostgreSQL gardent surtout les défauts des bibliothèques. Il n’y a pas de timeout de requête entrante. Un fournisseur de courriel bloqué peut retenir un worker longtemps.

## Pistes

- Fixer des timeouts HttpClient, SMTP et commande SQL.
- Ajouter `AddRequestTimeouts` pour les requêtes entrantes.
- Propager `RequestAborted` partout sur le chemin HTTP.

## Pour les agents

- No `AddRequestTimeouts`.
- No explicit HttpClient.Timeout or Npgsql Command Timeout.
- `SmtpProviderClient` constructs MailKit SmtpClient without Timeout.
- Cancellation dropped in some middleware/auth paths.
- Library defaults are not an application policy.
