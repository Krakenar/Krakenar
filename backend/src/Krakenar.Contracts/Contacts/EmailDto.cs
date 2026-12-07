namespace Krakenar.Contracts.Contacts;

public record EmailDto : ContactDto, IEmail
{
  public string Address { get; set; } = string.Empty;

  public EmailDto()
  {
  }

  public EmailDto(IEmail email) : this(email.Address, email.IsVerified)
  {
  }

  public EmailDto(string address, bool isVerified = false) : base(isVerified)
  {
    Address = address;
  }
}
