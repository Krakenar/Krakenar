using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class EventConfiguration : IEntityTypeConfiguration<EventEntity>
{
  public void Configure(EntityTypeBuilder<EventEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.Events), Schemas.Krakenar);
    builder.HasKey(x => x.EventId);

    builder.HasIndex(x => x.Id).IsUnique();
    builder.HasIndex(x => new { x.StreamId, x.Version }).IsUnique();

    builder.Property(x => x.StreamId).HasMaxLength(StreamId.MaximumLength);
    builder.Property(x => x.Principal).HasMaxLength(ActorId.MaximumLength);
    builder.Property(x => x.Subject).HasMaxLength(StreamId.MaximumLength);
    builder.Property(x => x.Type).HasMaxLength(byte.MaxValue);
  }
}
