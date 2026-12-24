using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Templates;

namespace Krakenar.Contracts.Messages;

public class MessageDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public MessageSenderDto Sender { get; set; } = new();
  public List<RecipientDto> Recipients { get; set; } = [];

  public MessageTemplateDto Template { get; set; } = new();

  public bool IgnoreUserLocale { get; set; }
  public LocaleDto? RequestedLocale { get; set; }
  public LocaleDto ResolvedLocale { get; set; } = new();

  public Dictionary<string, string> Variables { get; set; } = [];

  public string? Subject { get; set; }
  public TemplateContentDto Body { get; set; } = new();

  public bool IsDemo { get; set; }
  public bool IsDryRun { get; set; }

  public DateTime ScheduledOn { get; set; }
  public MessageStatus Status { get; set; }
  public Dictionary<string, string> ResultData { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is MessageDto message && message.Realm?.Id == Realm?.Id && message.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString()
  {
    StringBuilder value = new();
    if (Subject is not null)
    {
      value.Append(Subject).Append(" | ");
    }
    value.Append(base.ToString()).Append(" (Id=").Append(Id).Append(')');
    return value.ToString();
  }
}
