using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Users;

namespace Krakenar.Contracts.Passwords;

public class OneTimePasswordDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public string? Password { get; set; }

  public UserDto? User { get; set; }

  public DateTime? ExpiresOn { get; set; }
  public int? MaximumAttempts { get; set; }

  public int AttemptCount { get; set; }
  public bool HasValidationSucceeded { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is OneTimePasswordDto oneTimePassword && oneTimePassword.Realm?.Id == Realm?.Id && oneTimePassword.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
