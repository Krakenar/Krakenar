# 11-03 — Smoke tests Nginx/TLS

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Production-like smoke tests pass through Nginx and TLS after deployment.

## Lecture

Après déploiement, il faut appeler l’URL publique en HTTPS, via Nginx, et vérifier santé et login. Aucun script ni résultat n’est dans le dépôt. Un test local sur le port 8096 ne remplace pas ce passage.

## Pistes

- Écrire un smoke : HTTPS, certificat, `/health`, une route authentifiée.
- L’exécuter après chaque déploiement et joindre le résultat.

## Pour les agents

- Unknown. No smoke scripts or post-deploy job.
