# 03-07 — Idempotence des écritures

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 25 %  
**Statut :** Fail

**Énoncé de la checklist**

> POST/payment/job operations use idempotency protections when retries could duplicate work.

## Lecture

Un POST de création ou d’envoi de message, rejoué par un client, crée en général un nouvel objet. Certaines unicités transforment le rejeu en 409, ce qui n’est pas un succès idempotent. Les jobs Quartz sont en mémoire : deux instances de l’API peuvent traiter le même travail. Un message resté en `Processing` après un crash n’est pas repris.

## Pistes

- Accepter une clé d’idempotence sur les POST sensibles.
- Rendre les jobs sûrs en multi-instance (verrou base, Quartz cluster).
- Reprendre les messages coincés en Processing après un délai.

## Pour les agents

- No Idempotency-Key handling.
- Message send claims Pending → Processing; crash can leave Processing with no reclaim.
- Quartz is in-memory, no clustering.
- Outbox marks PublishedOn after handlers; unique (StreamId, Version) exists.
