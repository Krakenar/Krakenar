using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Messages;

public record SearchMessagesPayload : SearchPayload<MessageSort>
{
  public Guid? SenderId { get; set; }
  public Guid? TemplateId { get; set; }
  public Guid? UserId { get; set; }
  public bool? IsDemo { get; set; }
  public MessageStatus? Status { get; set; }
}
