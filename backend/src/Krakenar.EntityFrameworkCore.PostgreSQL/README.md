# Krakenar.EntityFrameworkCore.PostgreSQL

Provides PostgreSQL persistence for the Krakenar tool suite using Entity Framework Core.

## Migrations

This project is setup to use migrations. All the commands below must be executed in the solution directory.

### Schema compatibility and rollback

Krakenar schema migrations are forward-only. Within a major version, they stay backward compatible: a previous release of the same major is expected to keep working against a newer schema of that major.

The customer owns the data in their database and decides how to store, retain, and restore it. Backups are the customer's responsibility.

### Create a migration

To create a new migration, execute the following command. Do not forget to provide a migration name!

```sh
dotnet ef migrations add <YOUR_MIGRATION_NAME> --context KrakenarContext --project src/Krakenar.EntityFrameworkCore.PostgreSQL --startup-project src/Krakenar.Host
```

### Remove a migration

To remove the latest unapplied migration, execute the following command.

```sh
dotnet ef migrations remove --context KrakenarContext --project src/Krakenar.EntityFrameworkCore.PostgreSQL --startup-project src/Krakenar.Host
```

### Apply migrations

To apply pending migrations to the configured database, execute the following command.

```sh
dotnet ef database update --context KrakenarContext --project src/Krakenar.EntityFrameworkCore.PostgreSQL --startup-project src/Krakenar.Host
```

### Generate a script

To generate a script, execute the following command. Do not forget to provide a source migration name!

```sh
dotnet ef migrations script <SOURCE_MIGRATION> --context KrakenarContext --project src/Krakenar.EntityFrameworkCore.PostgreSQL --startup-project src/Krakenar.Host
```
