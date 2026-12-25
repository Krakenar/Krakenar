# 10-02 — Sauvegardes PostgreSQL propres

**Section :** 10. Backups, disaster recovery, and rollback  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> PostgreSQL has its own consistent backups; VM snapshots alone are not treated as sufficient DB protection.

## Lecture

Un snapshot de VM peut capturer PostgreSQL au milieu d’une écriture. Il faut une sauvegarde cohérente de la base, en plus des snapshots. Rien n’est documenté.

## Pistes

- Mettre en place pg_dump ou pgBackRest / Barman.
- Ne pas considérer le snapshot VM comme seule protection.

## Pour les agents

- Unknown. See also 04-05.
