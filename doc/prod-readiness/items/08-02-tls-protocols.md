# 08-02 — Certificat TLS et protocoles

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Valid TLS certificate is installed; TLS 1.2/1.3 is enabled; insecure protocols are disabled.

## Lecture

Le certificat et les versions TLS se vérifient sur le nom public, pas dans le code C#. Sans URL de production ni scan TLS, la note reste nulle. TLS 1.0/1.1 doivent être coupés.

## Pistes

- Installer un certificat valide pour le nom public.
- N’autoriser que TLS 1.2 et 1.3.
- Vérifier la chaîne et la date d’expiration.

## Pour les agents

- Unknown. Need live certificate evidence or user-provided URL.
- Do not invent a production hostname.
