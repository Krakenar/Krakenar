using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krakenar.EntityFrameworkCore.Configurations;

internal sealed class OutboxConfiguration : IEntityTypeConfiguration<OutboxEntity>
{
  public void Configure(EntityTypeBuilder<OutboxEntity> builder)
  {
    builder.ToTable(nameof(KrakenarContext.Outbox), Schemas.Krakenar);
    builder.HasKey(x => x.EventId);

    // TODO(fpion): indexes

    builder.HasOne(x => x.Event).WithOne(x => x.Outbox)
      .HasPrincipalKey<EventEntity>(x => x.EventId)
      .HasForeignKey<OutboxEntity>(x => x.EventId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
