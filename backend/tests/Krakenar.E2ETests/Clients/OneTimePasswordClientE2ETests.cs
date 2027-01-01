using Bogus;
using Krakenar.Client.Passwords;
using Krakenar.Client.Users;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Users;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class OneTimePasswordClientE2ETests : E2ETests
{
  private readonly Faker _faker = new();

  public OneTimePasswordClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "One-Time Passwords (OTP) should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient oneTimePasswordClient = new();
    OneTimePasswordClient oneTimePasswords = new(oneTimePasswordClient, KrakenarSettings);
    using HttpClient userClient = new();
    UserClient users = new(userClient, KrakenarSettings);

    Guid userId = Guid.Parse("1fc234db-0f36-4536-a29e-354157db5fa3");
    CreateOrReplaceUserPayload createOrReplaceUser = new(_faker.Person.UserName)
    {
      Email = new EmailPayload(_faker.Person.Email, isVerified: true)
    };
    CreateOrReplaceUserResult userResult = await users.CreateOrReplaceAsync(createOrReplaceUser, userId, RequestOptions);
    UserDto? user = userResult.User;
    Assert.NotNull(user);
    Assert.NotNull(user.Email);

    CreateOneTimePasswordPayload createOneTimePassword = new()
    {
      Id = Guid.NewGuid(),
      User = $"  {user.Email.Address.ToUpperInvariant()}  ",
      Characters = "1234567890",
      Length = 6,
      ExpiresOn = DateTime.UtcNow.AddMinutes(15),
      MaximumAttempts = 5
    };
    createOneTimePassword.CustomAttributes["IpAddress"] = _faker.Internet.Ip();
    OneTimePasswordDto oneTimePassword = await oneTimePasswords.CreateAsync(createOneTimePassword, RequestOptions);
    Assert.NotNull(oneTimePassword);
    Assert.Equal(createOneTimePassword.Id, oneTimePassword.Id);
    Assert.Equal(user, oneTimePassword.User);
    Assert.NotNull(oneTimePassword.Password);
    Assert.True(oneTimePassword.Password.All(createOneTimePassword.Characters!.Contains));
    Assert.Equal(createOneTimePassword.Length, oneTimePassword.Password.Length);
    Assert.NotNull(oneTimePassword.ExpiresOn);
    Assert.Equal(createOneTimePassword.ExpiresOn.Value, oneTimePassword.ExpiresOn.Value, TimeSpan.FromSeconds(10));
    Assert.Equal(createOneTimePassword.MaximumAttempts, oneTimePassword.MaximumAttempts);
    Assert.Equal(0, oneTimePassword.AttemptCount);
    Assert.False(oneTimePassword.HasValidationSucceeded);
    Assert.Equal(createOneTimePassword.CustomAttributes.Count, oneTimePassword.CustomAttributes.Count);
    foreach (KeyValuePair<string, string> customAttribute in createOneTimePassword.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value, oneTimePassword.CustomAttributes[customAttribute.Key]);
    }

    ValidateOneTimePasswordPayload validateOneTimePassword = new(oneTimePassword.Password);
    validateOneTimePassword.CustomAttributes["UserAgent"] = _faker.Internet.UserAgent();
    oneTimePassword = await oneTimePasswords.ValidateAsync(oneTimePassword.Id, validateOneTimePassword, RequestOptions);
    Assert.NotNull(oneTimePassword);
    Assert.Null(oneTimePassword.Password);
    Assert.Equal(1, oneTimePassword.AttemptCount);
    Assert.True(oneTimePassword.HasValidationSucceeded);
    Assert.Equal(2, oneTimePassword.CustomAttributes.Count);
    Assert.Equal(createOneTimePassword.CustomAttributes["IpAddress"], oneTimePassword.CustomAttributes["IpAddress"]);
    Assert.Equal(validateOneTimePassword.CustomAttributes["UserAgent"], oneTimePassword.CustomAttributes["UserAgent"]);

    oneTimePassword = (await oneTimePasswords.ReadAsync(oneTimePassword.Id, RequestOptions))!;
    Assert.NotNull(oneTimePassword);
    Assert.Null(oneTimePassword.Password);
    Assert.True(oneTimePassword.HasValidationSucceeded);
  }
}
