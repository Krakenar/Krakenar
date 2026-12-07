namespace Krakenar.Contracts.Contacts;

public record EmailPayload : ContactPayload, IEmail
{
  public string Address { get; set; } = string.Empty;

  public EmailPayload() : base()
  {
  }

  public EmailPayload(string address, bool isVerified = false) : base(isVerified)
  {
    Address = address;
  }
}
