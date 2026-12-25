# 02-11 — Limites de charge utile

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P1  
**Note :** 40 %  
**Statut :** Fail

**Énoncé de la checklist**

> Request body, upload, pagination, and payload limits are configured and tested.

## Lecture

La pagination de recherche est plafonnée, en général à 100 éléments, et cela est testé unitairement. Il n’y a pas de limite explicite de taille de corps HTTP, ni de test qui envoie une charge trop grosse. Sans plafond applicatif, on s’en remet aux défauts de Kestrel, jamais vérifiés ici.

## Pistes

- Configurer `MaxRequestBodySize` selon les vrais besoins de l’API.
- Garder le plafond de pagination et le tester aussi en HTTP.
- Ajouter un test qui attend 413 ou 400 sur un corps trop grand.

## Pour les agents

- `SearchValidator.MaximumLimit = 100`; unit tests exist.
- No Kestrel / FormOptions / RequestSizeLimit configuration found.
- No HTTP integration tests for oversized bodies.
- Checklist requires limits to be configured and tested.
