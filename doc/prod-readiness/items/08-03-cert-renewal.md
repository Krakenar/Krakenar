# 08-03 — Renouvellement de certificat

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Certificate renewal is automated and tested, with expiry monitoring.

## Lecture

Un certificat oublié expire et coupe le service. Il faut un renouvellement automatique, un essai réel, et une alerte avant expiration. Rien de cela n’est dans le dépôt.

## Pistes

- Automatiser Let’s Encrypt / ACME.
- Tester `certbot renew --dry-run` ou l’équivalent.
- Alerter 30 jours avant expiration.

## Pour les agents

- Unknown host item.
