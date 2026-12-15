using Krakenar.Contracts.Senders;

namespace Krakenar.Core.Senders.Settings;

public abstract record SenderSettings
{
  [JsonIgnore]
  public abstract SenderProvider Provider { get; }
}
