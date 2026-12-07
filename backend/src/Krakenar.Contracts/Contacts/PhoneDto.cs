namespace Krakenar.Contracts.Contacts;

public record PhoneDto : ContactDto, IPhone
{
  public string? CountryCode { get; set; }
  public string Number { get; set; } = string.Empty;
  public string? Extension { get; set; }
  public string E164Formatted { get; set; } = string.Empty;

  public PhoneDto()
  {
  }

  public PhoneDto(IPhone phone, string e164Formatted) : this(phone.CountryCode, phone.Number, phone.Extension, e164Formatted, phone.IsVerified)
  {
  }

  public PhoneDto(string? countryCode, string number, string? extension, string e164Formatted, bool isVerified = false) : base(isVerified)
  {
    CountryCode = countryCode;
    Number = number;
    Extension = extension;
    E164Formatted = e164Formatted;
  }
}
