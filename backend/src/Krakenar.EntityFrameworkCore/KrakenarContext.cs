using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

public sealed class KrakenarContext : DbContext
{
  public KrakenarContext(DbContextOptions<KrakenarContext> options) : base(options)
  {
  }

  internal DbSet<RealmEntity> Realms { get; private set; }
  internal DbSet<RoleEntity> Roles { get; private set; }
  internal DbSet<UserEntity> Users { get; private set; }
  internal DbSet<UserIdentifierEntity> UserIdentifiers { get; private set; }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
  }
}
