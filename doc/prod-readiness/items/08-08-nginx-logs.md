# 08-08 — Journaux Nginx

**Section :** 8. Nginx, TLS, and routing  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Access/error logs have retention, rotation, privacy controls, and usable correlation identifiers.

## Lecture

Les journaux Nginx servent à enquêter après un incident. Ils doivent tourner, ne pas garder trop longtemps des données personnelles, et idéalement porter un identifiant de corrélation repris par l’API. Rien n’est configuré dans le dépôt.

## Pistes

- Activer logrotate.
- Ajouter un request id transmis à l’API.
- Éviter de journaliser les jetons et mots de passe.

## Pour les agents

- Unknown host item.
