using Bogus;
using Krakenar.Client.Roles;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class UserClientE2ETests : E2ETests
{
  private const string PasswordString = "P@s$W0rD";
  private const string NextPassword = "N3w!PassX";

  private readonly Faker _faker = new();

  public UserClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Users should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient roleClient = new();
    RoleClient roles = new(roleClient, KrakenarSettings);
    using HttpClient userClient = new();
    UserClient users = new(userClient, KrakenarSettings);

    CreateOrReplaceRolePayload createOrReplaceRole = new("editor");
    RoleDto? editor = await roles.ReadAsync(id: null, createOrReplaceRole.UniqueName, RequestOptions);
    if (editor is null)
    {
      CreateOrReplaceRoleResult roleResult = await roles.CreateOrReplaceAsync(createOrReplaceRole, id: null, RequestOptions);
      editor = roleResult.Role;
      Assert.NotNull(editor);
    }

    Guid id = Guid.Parse("b4486f2a-56ca-4ec2-a1f9-45c22dc7a88f");
    UserDto? user = await users.ReadAsync(id, uniqueName: null, customIdentifier: null, RequestOptions);

    CreateOrReplaceUserPayload createOrReplaceUser = new("admin");
    CreateOrReplaceUserResult userResult = await users.CreateOrReplaceAsync(createOrReplaceUser, id, RequestOptions);
    Assert.Equal(userResult.Created, user is null);
    user = userResult.User;
    Assert.NotNull(user);
    Assert.Equal(id, user.Id);
    Assert.Equal(createOrReplaceUser.UniqueName, user.UniqueName);

    user = await users.EnableAsync(id, RequestOptions);
    Assert.False(user.IsDisabled);

    user = await users.ResetPasswordAsync(id, new ResetUserPasswordPayload(PasswordString), RequestOptions);
    Assert.True(user.HasPassword);

    using HttpClient contextualizedClient = new();
    KrakenarSettings.Subject = user.Id.ToString();
    UserClient contextualizedUsers = new(contextualizedClient, KrakenarSettings);
    UpdateUserPayload updateUser = new()
    {
      UniqueName = _faker.Person.UserName,
      Address = new Optional<AddressPayload>(new AddressPayload("150 Saint-Catherine St W", "Montreal", "CA", "H2X 3Y2", "QC")),
      Email = new Optional<EmailPayload>(new EmailPayload(_faker.Person.Email, isVerified: true)),
      Phone = new Optional<PhonePayload>(new PhonePayload("+15148454636", "CA", "123456", isVerified: true)),
      FirstName = new Optional<string>(_faker.Person.FirstName),
      LastName = new Optional<string>(_faker.Person.LastName),
      Birthdate = new Optional<DateTime?>(_faker.Person.DateOfBirth),
      Gender = new Optional<string>(_faker.Person.Gender.ToString()),
      Locale = new Optional<string>(_faker.Locale),
      TimeZone = new Optional<string>("America/Montreal"),
      Picture = new Optional<string>(_faker.Person.Avatar),
      Profile = new Optional<string>($"https://www.{_faker.Person.Website}/profile"),
      Website = new Optional<string>($"https://www.{_faker.Person.Website}"),
      CustomAttributes = new Dictionary<string, string>
      {
        ["HealthInsuranceNumber"] = _faker.Random.Replace("????-###-###")
      }
    };
    user = await contextualizedUsers.UpdateAsync(id, updateUser, RequestOptions);
    Assert.NotNull(user);
    Assert.Equal(updateUser.UniqueName, user.UniqueName);

    user = await contextualizedUsers.ChangePasswordAsync(id, new ChangeUserPasswordPayload(PasswordString, NextPassword), RequestOptions);
    Assert.True(user.HasPassword);
    Assert.Equal(user.Id, user.PasswordChangedBy?.Id);
    Assert.NotNull(user.PasswordChangedOn);
    Assert.Equal(DateTime.UtcNow, user.PasswordChangedOn.Value, TimeSpan.FromSeconds(10));

    user = await contextualizedUsers.DisableAsync(id, RequestOptions);
    Assert.True(user.IsDisabled);
    Assert.Equal(user.Id, user.DisabledBy?.Id);
    Assert.NotNull(user.DisabledOn);
    Assert.Equal(DateTime.UtcNow, user.DisabledOn.Value, TimeSpan.FromSeconds(10));

    user = await users.AssignRoleAsync(id, editor.UniqueName, RequestOptions);

    Assert.NotNull(updateUser.Address?.Value);
    Assert.NotNull(user.Address);
    Assert.Equal(updateUser.Address.Value.Street, user.Address.Street);
    Assert.Equal(updateUser.Address.Value.Locality, user.Address.Locality);
    Assert.Equal(updateUser.Address.Value.PostalCode, user.Address.PostalCode);
    Assert.Equal(updateUser.Address.Value.Region, user.Address.Region);
    Assert.Equal(updateUser.Address.Value.Country, user.Address.Country);
    Assert.False(string.IsNullOrWhiteSpace(user.Address.Formatted));
    Assert.False(user.Address.IsVerified);
    Assert.Null(user.Address.VerifiedBy);
    Assert.Null(user.Address.VerifiedOn);

    Assert.NotNull(updateUser.Email?.Value);
    Assert.NotNull(user.Email);
    Assert.Equal(updateUser.Email.Value.Address, user.Email.Address);
    Assert.True(user.Email.IsVerified);
    Assert.Equal(user.Id, user.Email.VerifiedBy?.Id);
    Assert.NotNull(user.Email.VerifiedOn);
    Assert.Equal(DateTime.UtcNow, user.Email.VerifiedOn.Value, TimeSpan.FromSeconds(10));

    Assert.NotNull(updateUser.Phone?.Value);
    Assert.NotNull(user.Phone);
    Assert.Equal(updateUser.Phone.Value.CountryCode, user.Phone.CountryCode);
    Assert.Equal(updateUser.Phone.Value.Number, user.Phone.Number);
    Assert.Equal(updateUser.Phone.Value.Extension, user.Phone.Extension);
    Assert.False(string.IsNullOrWhiteSpace(user.Phone.E164Formatted));
    Assert.True(user.Phone.IsVerified);
    Assert.Equal(user.Id, user.Phone.VerifiedBy?.Id);
    Assert.NotNull(user.Phone.VerifiedOn);
    Assert.Equal(DateTime.UtcNow, user.Phone.VerifiedOn.Value, TimeSpan.FromSeconds(10));

    Assert.True(user.IsConfirmed);
    Assert.Equal(updateUser.FirstName?.Value, user.FirstName);
    Assert.Equal(updateUser.LastName?.Value, user.LastName);
    Assert.NotNull(updateUser.Birthdate?.Value);
    Assert.NotNull(user.Birthdate);
    Assert.Equal(updateUser.Birthdate.Value.Value.ToUniversalTime(), user.Birthdate.Value.ToUniversalTime(), TimeSpan.FromSeconds(10));
    Assert.Equal(updateUser.Gender?.Value?.ToLowerInvariant(), user.Gender);
    Assert.Equal(updateUser.Locale?.Value, user.Locale?.Code);
    Assert.Equal(updateUser.TimeZone?.Value, user.TimeZone);
    Assert.Equal(updateUser.Picture?.Value, user.Picture);
    Assert.Equal(updateUser.Profile?.Value, user.Profile);
    Assert.Equal(updateUser.Website?.Value, user.Website);
    Assert.NotNull(updateUser.CustomAttributes);
    Assert.Equal(updateUser.CustomAttributes.Count, user.CustomAttributes.Count);
    foreach (KeyValuePair<string, string> customAttribute in updateUser.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value, user.CustomAttributes[customAttribute.Key]);
    }
    Assert.Equal(editor, Assert.Single(user.Roles));

    user = await users.UnassignAsync(id, editor.UniqueName, RequestOptions);
    Assert.Empty(user.Roles);

    user = await users.ReadAsync(id: null, user.UniqueName, customIdentifier: null, RequestOptions);
    Assert.NotNull(user);
    Assert.Equal(id, user.Id);
    Assert.Empty(user.Roles);

    string key = "Google";
    SaveUserIdentifierPayload saveUserIdentifier = new("1234567890");
    user = await users.SaveIdentifierAsync(user.Id, key, saveUserIdentifier, RequestOptions);
    Assert.NotNull(user);
    Assert.Single(user.CustomIdentifiers);
    Assert.Contains(user.CustomIdentifiers, i => i.Key == key && i.Value == saveUserIdentifier.Value);

    user = await users.ReadAsync(id: null, uniqueName: null, new CustomIdentifierDto(key, saveUserIdentifier.Value), RequestOptions);
    Assert.NotNull(user);
    Assert.Equal(id, user.Id);

    user = await users.RemoveIdentifierAsync(user.Id, key, RequestOptions);
    Assert.NotNull(user);
    Assert.Equal(id, user.Id);
    Assert.Empty(user.CustomIdentifiers);

    user = await users.EnableAsync(id, RequestOptions);
    Assert.False(user.IsDisabled);

    ResetUserPasswordPayload resetUserPassword = new(PasswordString);
    user = await users.ResetPasswordAsync(user.Id, resetUserPassword, RequestOptions);
    Assert.NotNull(user);
    Assert.Equal(id, user.Id);

    AuthenticateUserPayload authenticateUser = new(user.Email!.Address, PasswordString);
    user = await users.AuthenticateAsync(authenticateUser, RequestOptions);
    Assert.Equal(id, user.Id);
    Assert.NotNull(user.AuthenticatedOn);
    Assert.Equal(DateTime.UtcNow, user.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));

    user = await users.SignOutAsync(user.Id, RequestOptions);
    Assert.Equal(id, user.Id);

    SearchUsersPayload searchUsers = new()
    {
      HasPassword = true,
      IsDisabled = false,
      IsConfirmed = true,
      HasAuthenticated = true,
      Ids = [user.Id],
      Search = new TextSearch(["+15148454636"]),
      Limit = 1
    };
    SearchResults<UserDto> results = await users.SearchAsync(searchUsers, RequestOptions);
    Assert.Equal(1, results.Total);
    user = Assert.Single(results.Items);
    Assert.Equal(id, user.Id);

    string createdUniqueName = $"user_{Guid.NewGuid():N}";
    CreateOrReplaceUserPayload createUser = new(createdUniqueName)
    {
      Email = new EmailPayload($"{createdUniqueName}@example.com", isVerified: true)
    };
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(createUser, id: null, RequestOptions);
    Assert.True(created.Created);
    UserDto createdUser = created.User;
    Assert.NotEqual(id, createdUser.Id);
    Assert.Equal(createUser.UniqueName, createdUser.UniqueName);

    UserDto deleted = await users.DeleteAsync(createdUser.Id, RequestOptions);
    Assert.Equal(createdUser.Id, deleted.Id);
  }
}
