# 04-01 — PostgreSQL hors Internet

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P0  
**Note :** 5 %  
**Statut :** Unknown

**Énoncé de la checklist**

> Database is reachable only from authorized private network clients; TCP 5432 is not Internet-exposed.

## Lecture

Le dépôt ne décrit pas le réseau de production. Le Compose local publie PostgreSQL sur le port 5446, sur toutes les interfaces de la machine. C’est acceptable pour un poste de développement fermé, pas comme preuve qu’en production le port 5432 est invisible depuis Internet. Il faut un scan externe et la config pare-feu de la VM base.

## Pistes

- N’écouter PostgreSQL que sur le réseau privé entre VM API et VM base.
- Ne pas publier 5432/5446 sur 0.0.0.0 en production.
- Vérifier depuis l’extérieur que 5432 ne répond pas.

## Pour les agents

- Host item: repository cannot prove production isolation.
- `compose.yaml` publishes `5446:5432` with empty HostIp (all interfaces).
- Local `docker inspect Krakenar_postgres` confirms `HostIp` empty.
- Close only with firewall + external scan evidence. Do not print connection strings.
