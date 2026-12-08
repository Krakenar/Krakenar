using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Contacts.Validators;

namespace Krakenar.Core.Contacts;

public sealed class Email : Contact, IEmail
{
  public const int MaximumLength = byte.MaxValue;

  public string Address { get; }
  public string Normalized => Normalize(Address);

  public Email(string address, bool isVerified = false) : base(isVerified)
  {
    Address = address.Trim();
    new EmailValidator().ValidateAndThrow(this);
  }

  public static string Normalize(string value) => value.Trim().ToUpperInvariant();
  public static Email? TryCreate(IEmail? email) => email is null ? null : new(email.Address, email.IsVerified);

  public override bool Equals(object? obj) => obj is Email email && email.Address == Address;
  public override int GetHashCode() => Address.GetHashCode();
  public override string ToString() => Address;
}
