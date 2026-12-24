using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

public sealed class KrakenarContext : DbContext
{
  public KrakenarContext(DbContextOptions<KrakenarContext> options) : base(options)
  {
  }

  internal DbSet<ActorEntity> Actors => Set<ActorEntity>();
  internal DbSet<ApiKeyEntity> ApiKeys => Set<ApiKeyEntity>();
  internal DbSet<ApiKeyRoleEntity> ApiKeyRoles => Set<ApiKeyRoleEntity>();
  internal DbSet<BlacklistedTokenEntity> TokenBlacklist => Set<BlacklistedTokenEntity>();
  internal DbSet<ContentEntity> Contents => Set<ContentEntity>();
  internal DbSet<ContentLocaleEntity> ContentLocales => Set<ContentLocaleEntity>();
  internal DbSet<ContentTypeEntity> ContentTypes => Set<ContentTypeEntity>();
  internal DbSet<EventEntity> Events => Set<EventEntity>();
  internal DbSet<FieldDefinitionEntity> FieldDefinitions => Set<FieldDefinitionEntity>();
  internal DbSet<FieldIndexEntity> FieldIndex => Set<FieldIndexEntity>();
  internal DbSet<FieldTypeEntity> FieldTypes => Set<FieldTypeEntity>();
  internal DbSet<LanguageEntity> Languages => Set<LanguageEntity>();
  internal DbSet<MessageEntity> Messages => Set<MessageEntity>();
  internal DbSet<OneTimePasswordEntity> OneTimePasswords => Set<OneTimePasswordEntity>();
  internal DbSet<OutboxEntity> Outbox => Set<OutboxEntity>();
  internal DbSet<PublishedContentEntity> PublishedContents => Set<PublishedContentEntity>();
  internal DbSet<RealmEntity> Realms => Set<RealmEntity>();
  internal DbSet<RecipientEntity> Recipients => Set<RecipientEntity>();
  internal DbSet<RoleEntity> Roles => Set<RoleEntity>();
  internal DbSet<SenderEntity> Senders => Set<SenderEntity>();
  internal DbSet<SessionEntity> Sessions => Set<SessionEntity>();
  internal DbSet<TemplateEntity> Templates => Set<TemplateEntity>();
  internal DbSet<UniqueIndexEntity> UniqueIndex => Set<UniqueIndexEntity>();
  internal DbSet<UserEntity> Users => Set<UserEntity>();
  internal DbSet<UserIdentifierEntity> UserIdentifiers => Set<UserIdentifierEntity>();
  internal DbSet<UserRoleEntity> UserRoles => Set<UserRoleEntity>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
  }
}
