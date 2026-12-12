using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Senders;

public record SearchSendersPayload : SearchPayload<SenderSort>
{
  public SenderKind? Kind { get; set; }
  public SenderProvider? Provider { get; set; }
}
