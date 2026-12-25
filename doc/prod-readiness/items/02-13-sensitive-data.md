# 02-13 — Pas de fuite de données sensibles

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P1  
**Note :** 20 %  
**Statut :** Fail

**Énoncé de la checklist**

> Sensitive data is not returned inadvertently by entity serialization or error responses.

## Lecture

Plusieurs réponses renvoient des secrets en clair : mots de passe SMTP, clés SendGrid/Mailgun, jeton Twilio, refresh token de session, mot de passe OTP à la création. Les erreurs copient aussi toutes les données attachées à l’exception, y compris parfois le principal et le realm. Un usager authentifié, ou un journal trop bavard, peut donc voir des secrets qui devraient rester côté serveur.

## Pistes

- Ne plus renvoyer les secrets d’expéditeur en lecture ; seulement à la création, une fois.
- Ne pas sérialiser `RefreshToken` hors du flux d’émission prévu, ou le limiter au cookie HttpOnly.
- Filtrer `exception.Data` avant de l’inclure dans Problem Details.
- Ajouter des tests qui échouent si un secret apparaît dans une réponse GET.

## Pour les agents

- `Mapper.ToSender` deserializes provider settings including Password / ApiKey.
- `SessionDto.RefreshToken` is a public JSON property.
- OTP create returns plaintext password; API key secret returned on create (acceptable once if documented).
- `ErrorExtensions.ToError` copies all `exception.Data`.
- UserDto does not expose password hashes; RealmDto does not expose signing keys.
