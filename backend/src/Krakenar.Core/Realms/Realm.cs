using Krakenar.Contracts;
using Logitar;

namespace Krakenar.Core.Realms;

public class Realm
{
  public const string EntityType = "Realm";

  public int RealmId { get; private set; }
  public Guid Id { get; private set; }
  public long Version { get; private set; }

  public string UniqueSlug { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }
  public string? Url { get; private set; }

  public string Secret { get; private set; } = string.Empty;
  public string? SecretChangedBy { get; private set; }
  public DateTime SecretChangedOn { get; private set; }

  public string? AllowedUniqueNameCharacters { get; private set; }
  // TODO(fpion): PasswordSettings
  public bool RequireUniqueEmail { get; private set; }
  public bool RequireConfirmedAccount { get; private set; }

  public string? CustomAttributes { get; private set; }

  public string? CreatedBy { get; private set; }
  public DateTime CreatedOn { get; private set; }

  public string? UpdatedBy { get; private set; }
  public DateTime UpdatedOn { get; private set; }

  public Realm(string uniqueSlug, string secret, Guid? id = null, DateTime? createdOn = null)
  {
    createdOn = (createdOn ?? DateTime.Now).AsUniversalTime();

    Id = id ?? Guid.NewGuid();

    UniqueSlug = SlugHelper.Format(uniqueSlug);

    Secret = secret;
    SecretChangedBy = null; // TODO(fpion): implement
    SecretChangedOn = createdOn.Value;

    // TODO(fpion): domain change/event
  }

  private Realm()
  {
  }

  public virtual void SetSecret(string secret, DateTime? changedOn = null)
  {
    if (Secret != secret)
    {
      changedOn = (changedOn ?? DateTime.Now).AsUniversalTime();

      Secret = secret;
      SecretChangedBy = null; // TODO(fpion): implement
      SecretChangedOn = changedOn.Value;

      // TODO(fpion): domain change/event
    }
  }

  public virtual void SetUniqueSlug(string uniqueSlug, DateTime? changedOn = null)
  {
    uniqueSlug = SlugHelper.Format(uniqueSlug);
    if (UniqueSlug != uniqueSlug)
    {
      UniqueSlug = uniqueSlug;

      // TODO(fpion): domain change/event
    }
  }

  public virtual void Update(Optional<string>? displayName, Optional<string>? description, Optional<string>? url, DateTime? updatedOn = null)
  {
    // TODO(fpion): settings (4)

    int changes = 0;

    if (displayName is not null)
    {
      string? displayNameValue = displayName.Value?.CleanTrim();
      if (DisplayName != displayNameValue)
      {
        DisplayName = displayNameValue;
        changes++;
      }
    }

    if (description is not null)
    {
      string? descriptionValue = description.Value?.CleanTrim();
      if (Description != descriptionValue)
      {
        Description = descriptionValue;
        changes++;
      }
    }

    if (url is not null)
    {
      string? urlValue = url.Value?.CleanTrim();
      if (Url != urlValue)
      {
        Url = urlValue;
        changes++;
      }
    }

    if (changes > 0)
    {
      // TODO(fpion): domain change/event
    }
  }

  // TODO(fpion): implement

  public override bool Equals(object? obj) => obj is Realm realm && realm.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueSlug} | {base.ToString()} (Id={Id})";
}
