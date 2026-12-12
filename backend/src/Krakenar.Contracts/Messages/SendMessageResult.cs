namespace Krakenar.Contracts.Messages;

public record SendMessageResult
{
  public List<Guid> Ids { get; set; } = [];

  public SendMessageResult()
  {
  }

  public SendMessageResult(IEnumerable<Guid> ids)
  {
    Ids.AddRange(ids);
  }
}
