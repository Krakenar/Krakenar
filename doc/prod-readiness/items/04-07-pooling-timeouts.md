# 04-07 — Pool, timeouts et max connexions

**Section :** 4. PostgreSQL access and data integrity  
**Priorité :** P1  
**Note :** 20 %  
**Statut :** Fail

**Énoncé de la checklist**

> Connection pooling, command timeouts, and maximum DB connections are sized for combined API replicas.

## Lecture

Npgsql a un pool par défaut, mais l’application ne fixe ni taille de pool, ni timeout de commande, ni plafond aligné sur `max_connections` de PostgreSQL. Si l’on lance plusieurs conteneurs API, chacun ouvre son propre pool. On peut saturer la base sans l’avoir prévu.

## Pistes

- Fixer `Maximum Pool Size` et `Command Timeout` dans la chaîne ou le DbContext.
- Calculer : réplicas × pool + jobs + admin < max_connections.
- Surveiller le nombre de connexions.

## Pour les agents

- `UseNpgsql(connectionString)` only sets MigrationsAssembly.
- Sample connection strings have no pool/timeout parameters.
- Health check uses default DbContext timeouts.
