using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;

namespace Krakenar.Contracts.Users;

public class UserDto : IAggregateDto
{
  // TODO(fpion): complete this

  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public string UniqueName { get; set; } = string.Empty;

  public string? FirstName { get; set; }
  public string? MiddleName { get; set; }
  public string? LastName { get; set; }
  public string? FullName { get; set; }

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];
  public List<RoleDto> Roles { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is UserDto user
    && user.Realm?.Id == Realm?.Id
    && user.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{FullName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
