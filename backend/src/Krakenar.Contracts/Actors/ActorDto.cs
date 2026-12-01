using System.Text;

namespace Krakenar.Contracts.Actors;

public class ActorDto
{
  public Guid? RealmId { get; set; }

  public Guid Id { get; set; }
  public ActorType Type { get; set; }
  public bool IsDeleted { get; set; }

  public string DisplayName { get; set; } = string.Empty;
  public string? EmailAddress { get; set; }
  public string? PictureUrl { get; set; }

  public override bool Equals(object? obj) => obj is ActorDto actor
    && actor.RealmId == RealmId
    && actor.Id == Id
    && actor.Type == Type;
  public override int GetHashCode() => HashCode.Combine(RealmId, Id, Type);
  public override string ToString()
  {
    StringBuilder value = new();
    value.Append(DisplayName);
    if (EmailAddress is not null)
    {
      value.Append(" <").Append(EmailAddress).Append('>');
    }
    value.Append(" (").Append(Type).Append(".Id=").Append(Id);
    return value.ToString();
  }
}
