# 02-14 — Tests de scénarios d’abus

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P1  
**Note :** 10 %  
**Statut :** Fail

**Énoncé de la checklist**

> Abuse scenarios (credential stuffing, enumeration, replay, malicious uploads) are tested where relevant.

## Lecture

Le login peut renvoyer un message générique quand le détail d’erreur est masqué, ce qui limite un peu l’énumération. Il n’existe aucun test HTTP de bourrage d’identifiants, de rejeu de jeton, ou de limite 429. Les tests d’intégration actuels appellent les services, pas le pipeline HTTP. Les uploads ne s’appliquent pas : l’API n’en a pas.

## Pistes

- Ajouter des tests WebApplicationFactory : trop de logins, mauvais mots de passe, rejeu de refresh.
- Vérifier que les messages d’échec restent génériques.
- Marquer les uploads N/A tant qu’aucune API de fichier n’existe.

## Pour les agents

- No HTTP abuse tests; integration tests skip Web/Host/HTTP by project skill.
- AccountController maps UnauthorizedException to generic InvalidCredentials when ExposeErrorDetail is false.
- Token blacklist unit tests exist; access tokens are not consumable.
- Uploads: N/A for the product today, still untested as a category.
