# 06-05 — Tag ou digest de release

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P0  
**Note :** 15 %  
**Statut :** Fail

**Énoncé de la checklist**

> Image tags or digests are recorded so the exact running release can be reproduced and rolled back.

## Lecture

Le workflow Docker sait produire des tags, mais il ne peut pas builder le Dockerfile actuel. Compose utilise l’image locale `krakenar` sans tag. Aucun digest de production n’est noté. En incident, on ne saurait pas quelle image exacte relancer, ni laquelle était la précédente.

## Pistes

- Réparer le workflow, pousser un tag immuable et le digest.
- Noter digest, commit et date dans le ticket de release.
- Conserver l’image précédente pour rollback.

## Pour les agents

- docker/metadata-action tags logitar/krakenar.
- Workflow Dockerfile path is stale.
- compose image: krakenar with no tag/digest.
- No release record in docs.
