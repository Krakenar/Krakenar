using Krakenar.EventSourcing;

namespace Krakenar.Core.Configuration;

public sealed class ConfigurationId : IEntityProvider2
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public ConfigurationId()
  {
    StreamId = new(ConfigurationAggregate.EntityType);
  }

  public EntityKey GetEntityKey() => new(ConfigurationAggregate.EntityType, Guid.Empty);

  public override bool Equals(object? obj) => obj is ConfigurationId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
