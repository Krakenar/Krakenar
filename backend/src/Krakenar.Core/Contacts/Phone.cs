using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Contacts.Validators;
using Logitar;

namespace Krakenar.Core.Contacts;

public sealed class Phone : Contact, IPhone
{
  public const int CountryCodeLength = 2;
  public const int NumberMaximumLength = 20;
  public const int ExtensionMaximumLength = 10;

  public string? CountryCode { get; }
  public string Number { get; }
  public string? Extension { get; }

  public Phone(string number, string? countryCode = null, string? extension = null, bool isVerified = false) : base(isVerified)
  {
    CountryCode = countryCode?.CleanTrim()?.ToUpperInvariant();
    Number = number.Trim();
    Extension = extension?.CleanTrim();
    new PhoneValidator().ValidateAndThrow(this);
  }

  public static Phone? TryCreate(IPhone? phone) => phone is null ? null : new(phone.Number, phone.CountryCode, phone.Extension, phone.IsVerified);

  public override bool Equals(object? obj) => obj is Phone phone && phone.CountryCode == CountryCode && phone.Number == Number && phone.Extension == Extension;
  public override int GetHashCode() => HashCode.Combine(CountryCode, Number, Extension);
  public override string ToString() => this.FormatToE164();
}
