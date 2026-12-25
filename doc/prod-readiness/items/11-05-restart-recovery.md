# 11-05 — Reprise après crash ou reboot

**Section :** 11. Testing and release validation  
**Priorité :** P0  
**Note :** 5 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Container crash, Docker restart, and Web VM restart have been tested; the API recovers as designed.

## Lecture

Compose a une politique de redémarrage, mais personne n’a consigné un essai : tuer le conteneur, redémarrer Docker, redémarrer la VM, puis vérifier que l’API revient. Une politique n’est pas un test.

## Pistes

- Répéter les trois scénarios en staging.
- Vérifier migrations, jobs et `/health` après reprise.

## Pour les agents

- restart: unless-stopped is not a recovery test.
- No chaos/restart scripts.
