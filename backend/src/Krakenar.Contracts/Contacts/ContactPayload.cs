namespace Krakenar.Contracts.Contacts;

public abstract record ContactPayload : IContact
{
  public bool IsVerified { get; set; }

  protected ContactPayload()
  {
  }

  protected ContactPayload(bool isVerified)
  {
    IsVerified = isVerified;
  }
}
