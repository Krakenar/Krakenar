using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;

namespace Krakenar.Contracts.Sessions;

public class SessionDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public UserDto User { get; set; } = new();

  public bool IsPersistent { get; set; }
  public string? RefreshToken { get; set; }

  public bool IsActive { get; set; }
  public ActorDto? SignedOutBy { get; set; }
  public DateTime? SignedOutOn { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is SessionDto session && session.User.Realm?.Id == User.Realm?.Id && session.Id == Id;
  public override int GetHashCode() => HashCode.Combine(User.Realm?.Id, Id);
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
