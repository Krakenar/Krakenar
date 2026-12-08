using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();
  private readonly FakeUniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly CreateOrReplaceUserCommandHandler _handler;
  private readonly ActingParty _party;
  private readonly Realm _realm;

  public CreateOrReplaceUserCommandHandlerTests()
  {
    _handler = new CreateOrReplaceUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _realm = new RealmBuilder().WithId(_faker.Random.Guid()).WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns(_realm);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Theory(DisplayName = "It should create a new user.")]
  [InlineData(null)]
  [InlineData("73a33b25-91cf-4d70-9868-19a42473aecb")]
  public async Task Given_NotExists_When_HandleAsync_Then_Created(string? idValue)
  {
    Guid? id = idValue is null ? null : Guid.Parse(idValue);
    CreateOrReplaceUserPayload payload = Payload();
    UserDto dto = Dto();
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(dto);

    User? created = null;
    _userRepository.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => created = user);

    CreateOrReplaceUserResult result = await _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, id), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.User);
    Assert.NotNull(created);
    Assert.Same(_realm, created.Realm);
    Assert.Equal(payload.UniqueName, created.UniqueName);
    Assert.Equal(payload.FirstName!.Trim(), created.FirstName);
    Assert.Equal(payload.LastName!.Trim(), created.LastName);
    Assert.Equal(payload.Birthdate, created.Birthdate);
    Assert.Equal(payload.Gender!.Trim(), created.Gender);
    Assert.Equal(payload.Locale!.Trim(), created.Locale);
    Assert.Equal(payload.TimeZone!.Trim(), created.TimeZone);
    Assert.Equal(payload.Picture!.Trim(), created.Picture);
    Assert.Equal(payload.Profile!.Trim(), created.Profile);
    Assert.Equal(payload.Website!.Trim(), created.Website);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), CustomAttributesHelper.Decode(created.CustomAttributes)[payload.CustomAttributes[0].Key]);
    Assert.Equal(_party.Principal.GetActorId(), created.CreatedBy);
    Assert.Equal(PersonName.BuildFullName(created.FirstName, created.MiddleName, created.LastName), created.FullName);
    if (id.HasValue)
    {
      Assert.Equal(id.Value, created.Id);
      _userRepository.Verify(x => x.LoadAsync(id.Value, _cancellationToken), Times.Once);
    }
    else
    {
      Assert.NotEqual(Guid.Empty, created.Id);
      _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    _permissionService.Verify(x => x.CheckAsync(Actions.CreateUser, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.EnsureUniqueAsync(created, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Add(created), Times.Once);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create a user without a realm.")]
  public async Task Given_NoRealm_When_HandleAsync_Then_CreatedWithoutRealm()
  {
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(Dto());
    User? created = null;
    _userRepository.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => created = user);

    CreateOrReplaceUserResult result = await _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.Null(created.Realm);
    Assert.Null(created.RealmId);
  }

  [Fact(DisplayName = "It should replace an existing user.")]
  public async Task Given_Found_When_HandleAsync_Then_Replaced()
  {
    string originalKey = Key();
    User user = new UserBuilder()
      .WithUniqueName("guest")
      .WithRealm(_realm)
      .WithParty(_party)
      .WithFirstName("Guest")
      .WithEmail(new EmailPayload("guest@example.com"))
      .WithCustomAttribute(originalKey, bool.FalseString)
      .Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    CreateOrReplaceUserPayload payload = Payload();
    payload.UniqueName = "admin";
    UserDto dto = Dto();
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceUserResult result = await _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, user.Id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.User);
    Assert.Equal("admin", user.UniqueName);
    Assert.Equal("ADMIN", user.UniqueNameNormalized);
    Assert.Equal(payload.FirstName!.Trim(), user.FirstName);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(user.CustomAttributes);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), customAttributes[payload.CustomAttributes[0].Key]);
    Assert.False(customAttributes.ContainsKey(originalKey));

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.EnsureUniqueAsync(user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should clear a profile field that the replacement omits.")]
  public async Task Given_OmittedProfile_When_HandleAsync_Then_Cleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName("Ada").WithEmail(new EmailPayload("ada@example.com")).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload("admin"), user.Id), _cancellationToken);

    Assert.Null(user.FirstName);
    _userRepository.Verify(x => x.Update(user), Times.Once);
  }

  [Fact(DisplayName = "It should store the email, its normalized form and the verified flag.")]
  public async Task Given_Email_When_HandleAsync_Then_EmailStored()
  {
    User? created = null;
    _userRepository.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => created = user);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Equal("ada@example.com", created.EmailAddress);
    Assert.Equal("ADA@EXAMPLE.COM", created.EmailAddressNormalized);
    Assert.Equal(_party.Principal.GetActorId(), created.EmailVerifiedBy);
    Assert.NotNull(created.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should store the address columns.")]
  public async Task Given_Address_When_HandleAsync_Then_AddressStored()
  {
    User? created = null;
    _userRepository.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => created = user);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Equal("1 Main", created.AddressStreet);
    Assert.Equal("Town", created.AddressLocality);
    Assert.Equal("CA", created.AddressCountry);
    Assert.Equal("H0H 0H0", created.AddressPostalCode);
    Assert.Equal("QC", created.AddressRegion);
    Assert.Null(created.AddressVerifiedBy);
    Assert.Null(created.AddressVerifiedOn);
  }

  [Fact(DisplayName = "It should store the phone columns.")]
  public async Task Given_Phone_When_HandleAsync_Then_PhoneStored()
  {
    User? created = null;
    _userRepository.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => created = user);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<User>(), _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Equal("(514) 845-4636", created.PhoneNumber);
    Assert.Equal("CA", created.PhoneCountryCode);
    Assert.Equal("+15148454636", created.PhoneE164Formatted);
    Assert.Null(created.PhoneExtension);
    Assert.Null(created.PhoneVerifiedBy);
    Assert.Null(created.PhoneVerifiedOn);
  }

  [Fact(DisplayName = "It should replace the stored email.")]
  public async Task Given_ExistingEmail_When_HandleAsync_Then_EmailReplaced()
  {
    User user = new UserBuilder().WithUniqueName("guest").WithEmail(new EmailPayload("guest@example.com")).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), user.Id), _cancellationToken);

    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Equal("ADA@EXAMPLE.COM", user.EmailAddressNormalized);
    Assert.Equal(_party.Principal.GetActorId(), user.EmailVerifiedBy);
    Assert.NotNull(user.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should clear the email when the replacement omits it.")]
  public async Task Given_OmittedEmail_When_HandleAsync_Then_EmailCleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("ada@example.com", isVerified: true)).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(Dto());

    await _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload("admin"), user.Id), _cancellationToken);

    Assert.Null(user.EmailAddress);
    Assert.Null(user.EmailAddressNormalized);
    Assert.Null(user.EmailVerifiedBy);
    Assert.Null(user.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should reject an email that is already used when a unique email is required.")]
  public async Task Given_EmailConflict_When_HandleAsync_Then_EmailAddressAlreadyUsedException()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    Guid conflictId = _faker.Random.Guid();
    Mock<IUserQuerier> querier = new();
    querier.Setup(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
    querier.Setup(x => x.FindIdsAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>())).ReturnsAsync([conflictId]);
    CreateOrReplaceUserCommandHandler handler = new(
      _applicationContext.Object,
      _permissionService.Object,
      new UserManager(_applicationContext.Object, new Mock<IPasswordManager>().Object, querier.Object, _userRepository.Object),
      _userQuerier.Object,
      _userRepository.Object);

    EmailAddressAlreadyUsedException exception = await Assert.ThrowsAsync<EmailAddressAlreadyUsedException>(
      () => handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken));

    Assert.Equal("The specified email address is already used.", exception.Message);
    Assert.Equal(_realm.Id, exception.Data["RealmId"]);
    Assert.Equal("ada@example.com", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(User.EmailAddress), exception.Data["PropertyName"]);
    Assert.Equal(new[] { conflictId }, Assert.IsType<Guid[]>(exception.Data["ConflictIds"]));
    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceUserPayload payload = new("invalid!")
    {
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, Id: null), _cancellationToken));

    Assert.Equal(3, exception.Errors.Count());
    Assert.Contains(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator" && e.PropertyName == "UniqueName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "CustomAttributes[0].Value");
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the user when the unique name is already used.")]
  public async Task Given_UniqueNameConflict_When_HandleAsync_Then_NotSaved()
  {
    _userManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<User>(), _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(_realm.Id, User.EntityType, _faker.Random.Guid(), _faker.Random.Guid(), "admin", nameof(User.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken));

    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create a user when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateUser, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateUser, entity: null, _realm.Id));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(Payload(), Id: null), _cancellationToken));

    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "It should reject an empty or white-space unique name.")]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_BlankUniqueName_When_HandleAsync_Then_ValidationException(string uniqueName)
  {
    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload(uniqueName), Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "UniqueName");
    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a unique name that is one character over the maximum length.")]
  public async Task Given_UniqueNameTooLong_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceUserPayload payload = new(_faker.Random.String2(byte.MaxValue + 1, "abcdefghijklmnopqrstuvwxyz"));

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "UniqueName");
  }

  [Fact(DisplayName = "It should reject duplicate custom attribute keys before creating the user.")]
  public async Task Given_DuplicateCustomAttributes_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceUserPayload payload = new("admin")
    {
      CustomAttributes = [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "CustomAttributesValidator" && e.PropertyName == "CustomAttributes");
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should not change the loaded user when replacing it is denied.")]
  public async Task Given_ReplacePermissionDenied_When_HandleAsync_Then_UserUnchanged()
  {
    User user = new UserBuilder().WithUniqueName("guest").WithFirstName("Guest").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, user.GetEntityId(), _realm.Id));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload("admin"), user.Id), _cancellationToken));

    Assert.Equal("guest", user.UniqueName);
    Assert.Equal("Guest", user.FirstName);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the user when the replacement unique name is already used.")]
  public async Task Given_ReplaceConflict_When_HandleAsync_Then_NotSaved()
  {
    User user = new UserBuilder().WithUniqueName("guest").WithFirstName("Guest").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userManager.Setup(x => x.EnsureUniqueAsync(user, _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(realmId: null, User.EntityType, user.Id, _faker.Random.Guid(), "admin", nameof(User.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(new CreateOrReplaceUserPayload("admin"), user.Id), _cancellationToken));

    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new CreateOrReplaceUserCommand(null!, Id: null), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private CreateOrReplaceUserPayload Payload()
  {
    string firstName = _faker.Name.FirstName().Trim();
    string lastName = _faker.Name.LastName().Trim();
    return new CreateOrReplaceUserPayload("admin")
    {
      Address = new AddressPayload("  1 Main  ", " Town ", "CA", " H0H 0H0 ", " QC "),
      Email = new EmailPayload("  ada@example.com  ", isVerified: true),
      Phone = new PhonePayload("  (514) 845-4636  ", "CA", extension: null),
      FirstName = $"  {firstName}  ",
      MiddleName = "  Lou  ",
      LastName = $"  {lastName}  ",
      Nickname = "  Addie  ",
      Birthdate = new DateTime(1990, 4, 5),
      Gender = "  female  ",
      Locale = "fr-CA",
      TimeZone = "America/Toronto",
      Picture = "  https://example.com/a.png  ",
      Profile = "  https://example.com/ada  ",
      Website = "  https://example.com  ",
      CustomAttributes = [new CustomAttributeDto(Key(), $"  {_faker.Commerce.Product()}  ")]
    };
  }

  private UserDto Dto() => new()
  {
    Id = _faker.Random.Guid(),
    UniqueName = _faker.Internet.UserName()
  };

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz_");
}
