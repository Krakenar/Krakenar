using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Users.Events;

public class UserUpdated : HistoryEvent
{
  public Change<AddressPayload>? Address { get; set; }
  public Change<EmailPayload>? Email { get; set; }
  public Change<PhonePayload>? Phone { get; set; }

  public Change<string>? FirstName { get; set; }
  public Change<string>? MiddleName { get; set; }
  public Change<string>? LastName { get; set; }
  // TODO(fpion): FullName
  public Change<string>? Nickname { get; set; }

  public Change<DateTime?>? Birthdate { get; set; }
  public Change<string>? Gender { get; set; }
  public Change<string>? Locale { get; set; }
  public Change<string>? TimeZone { get; set; }

  public Change<string>? Picture { get; set; }
  public Change<string>? Profile { get; set; }
  public Change<string>? Website { get; set; }

  public Change<IReadOnlyDictionary<string, string>>? CustomAttributes { get; set; }

  public bool HasChanges() => Address is not null || Email is not null || Phone is not null
    || FirstName is not null || MiddleName is not null || LastName is not null || Nickname is not null
    || Birthdate is not null || Gender is not null || Locale is not null || TimeZone is not null
    || Picture is not null || Profile is not null || Website is not null
    || CustomAttributes is not null;
}
