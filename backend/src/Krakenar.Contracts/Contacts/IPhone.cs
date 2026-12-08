namespace Krakenar.Contracts.Contacts;

public interface IPhone : IContact
{
  string? CountryCode { get; }
  string Number { get; }
  string? Extension { get; }
}
