# 06-08 — Capacités Linux réduites

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Linux capabilities are minimized; `no-new-privileges` and read-only filesystems are evaluated.

## Lecture

Le processus n’est pas root, ce qui réduit déjà la surface. Compose n’enlève pas les capacités Linux, n’active pas `no-new-privileges`, et n’évalue pas un système de fichiers en lecture seule. La checklist demande au moins d’évaluer ces options.

## Pistes

- Ajouter `security_opt: [no-new-privileges:true]` et `cap_drop: [ALL]`.
- Essayer `read_only: true` avec un tmpfs pour les fichiers temporaires.
- Noter le résultat de l’essai, même si read-only est refusé.

## Pour les agents

- No cap_drop, no-new-privileges, or read_only in compose.yaml.
- Non-root USER is present but does not satisfy this P1 by itself.
