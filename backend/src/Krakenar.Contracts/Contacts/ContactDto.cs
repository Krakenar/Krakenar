using Krakenar.Contracts.Actors;

namespace Krakenar.Contracts.Contacts;

public abstract record ContactDto : IContact
{
  public bool IsVerified { get; set; }
  public ActorDto? VerifiedBy { get; set; }
  public DateTime? VerifiedOn { get; set; }

  protected ContactDto()
  {
  }

  protected ContactDto(bool isVerified)
  {
    IsVerified = isVerified;
  }
}
