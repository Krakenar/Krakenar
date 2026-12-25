# 08-09 — nginx -t et rollback

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> `nginx -t` runs before reload; rollback is available for configuration changes.

## Lecture

Recharger Nginx avec une config invalide peut couper le site. La procédure minimale est : tester, puis recharger, avec l’ancienne config sous la main. Cette procédure n’est pas écrite ici.

## Pistes

- Toujours `nginx -t` avant reload.
- Versionner la config et garder la précédente.
- Répéter un rollback.

## Pour les agents

- Unknown. Need runbook or host evidence.
