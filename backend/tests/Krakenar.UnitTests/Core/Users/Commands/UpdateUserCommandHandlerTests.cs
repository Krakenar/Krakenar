using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateUserCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();
  private readonly FakeUniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IUserManager> _userManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly UpdateUserCommandHandler _handler;
  private readonly ActingParty _party;

  public UpdateUserCommandHandlerTests()
  {
    _handler = new UpdateUserCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _userManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _userManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateUserCommand(id, new UpdateUserPayload()), _cancellationToken));

    Assert.Equal(realm.Id, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the user.")]
  public async Task Given_User_When_HandleAsync_Then_Updated()
  {
    string originalKey = Key();
    User user = new UserBuilder()
      .WithUniqueName("guest")
      .WithParty(_party)
      .WithFirstName("Guest")
      .WithEmail(new EmailPayload("guest@example.com"))
      .WithCustomAttribute(originalKey, bool.FalseString)
      .Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);

    string firstName = _faker.Name.FirstName().Trim();
    string key = Key();
    string value = _faker.Commerce.Product();
    UpdateUserPayload payload = new()
    {
      UniqueName = "admin",
      FirstName = new Optional<string>($"  {firstName}  "),
      Birthdate = new Optional<DateTime?>(new DateTime(1990, 4, 5)),
      CustomAttributes = [new CustomAttributeDto(key, value)]
    };
    UserDto dto = new()
    {
      Id = user.Id,
      UniqueName = payload.UniqueName
    };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("admin", user.UniqueName);
    Assert.Equal("ADMIN", user.UniqueNameNormalized);
    Assert.Equal(firstName, user.FirstName);
    Assert.Equal("guest@example.com", user.EmailAddress);
    Assert.Equal(payload.Birthdate.Value, user.Birthdate);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(user.CustomAttributes);
    Assert.Equal(value, Assert.Single(customAttributes).Value);
    Assert.Equal(key, Assert.Single(customAttributes).Key);

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, user, _cancellationToken), Times.Once);
    _userManager.Verify(x => x.EnsureUniqueAsync(user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should keep the user unchanged when the payload does not request a change.")]
  public async Task Given_BlankChanges_When_HandleAsync_Then_UserUnchanged()
  {
    string firstName = _faker.Name.FirstName().Trim();
    User user = new UserBuilder().WithUniqueName("admin").WithFirstName(firstName).WithEmail(new EmailPayload("ada@example.com")).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    UpdateUserPayload payload = new()
    {
      UniqueName = "   "
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Equal("admin", user.UniqueName);
    Assert.Equal(firstName, user.FirstName);
    Assert.Equal("ada@example.com", user.EmailAddress);
    _userRepository.Verify(x => x.Update(user), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "admin!",
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateUserCommand(_faker.Random.Guid(), payload), _cancellationToken));

    Assert.Equal(3, exception.Errors.Count());
    Assert.Contains(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator" && e.PropertyName == "UniqueName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "CustomAttributes[0].Value");
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not update the user when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotUpdated()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithParty(_party).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new UpdateUserCommand(user.Id, new UpdateUserPayload { UniqueName = "guest" }), _cancellationToken));

    Assert.Equal("admin", user.UniqueName);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should clear a field when the payload asks to.")]
  public async Task Given_ClearingPayload_When_HandleAsync_Then_Cleared()
  {
    User user = new UserBuilder()
      .WithUniqueName("admin")
      .WithFirstName(_faker.Name.FirstName().Trim())
      .WithEmail(new EmailPayload("ada@example.com"))
      .WithCustomAttribute(Key(), _faker.Random.AlphaNumeric(4))
      .Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });
    UpdateUserPayload payload = new()
    {
      FirstName = new Optional<string>("   "),
      Birthdate = new Optional<DateTime?>(null),
      CustomAttributes = []
    };

    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Equal("admin", user.UniqueName);
    Assert.Null(user.FirstName);
    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Null(user.Birthdate);
    Assert.Null(user.CustomAttributes);
  }

  [Fact(DisplayName = "It should store the email, its normalized form and the verified flag.")]
  public async Task Given_Email_When_HandleAsync_Then_EmailStored()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("guest@example.com")).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    UpdateUserPayload payload = new()
    {
      Email = new Optional<EmailPayload>(new EmailPayload("  ada@example.com  ", isVerified: true))
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Equal("ADA@EXAMPLE.COM", user.EmailAddressNormalized);
    Assert.Equal(_party.Principal.GetActorId(), user.EmailVerifiedBy);
    Assert.NotNull(user.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should clear the email when the payload value is null.")]
  public async Task Given_NullEmail_When_HandleAsync_Then_EmailCleared()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("ada@example.com", isVerified: true)).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    UpdateUserPayload payload = new()
    {
      Email = new Optional<EmailPayload>(null)
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Null(user.EmailAddress);
    Assert.Null(user.EmailAddressNormalized);
    Assert.Null(user.EmailVerifiedBy);
    Assert.Null(user.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should record a verified flag when the address is otherwise unchanged.")]
  public async Task Given_VerificationChange_When_HandleAsync_Then_Verified()
  {
    User user = new UserBuilder().WithUniqueName("admin").WithEmail(new EmailPayload("ada@example.com")).Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    UpdateUserPayload payload = new()
    {
      Email = new Optional<EmailPayload>(new EmailPayload("ada@example.com", isVerified: true))
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Equal("ada@example.com", user.EmailAddress);
    Assert.Equal(_party.Principal.GetActorId(), user.EmailVerifiedBy);
    Assert.NotNull(user.EmailVerifiedOn);
  }

  [Fact(DisplayName = "It should store the address and the phone, and drop a white-space extension.")]
  public async Task Given_AddressAndPhone_When_HandleAsync_Then_ContactsStored()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    UpdateUserPayload payload = new()
    {
      Address = new Optional<AddressPayload>(new AddressPayload("  1 Main  ", "  Town  ", "CA", "  H0H 0H0  ", "   ", isVerified: true)),
      Phone = new Optional<PhonePayload>(new PhonePayload("  (514) 845-4636  ", "CA", extension: null, isVerified: true))
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateUserCommand(user.Id, payload), _cancellationToken));

    Assert.Equal("1 Main", user.AddressStreet);
    Assert.Equal("Town", user.AddressLocality);
    Assert.Equal("CA", user.AddressCountry);
    Assert.Equal("H0H 0H0", user.AddressPostalCode);
    Assert.Null(user.AddressRegion);
    Assert.Equal(_party.Principal.GetActorId(), user.AddressVerifiedBy);
    Assert.NotNull(user.AddressVerifiedOn);
    Assert.Equal("(514) 845-4636", user.PhoneNumber);
    Assert.Equal("CA", user.PhoneCountryCode);
    Assert.Equal("+15148454636", user.PhoneE164Formatted);
    Assert.Null(user.PhoneExtension);
    Assert.Equal(_party.Principal.GetActorId(), user.PhoneVerifiedBy);
    Assert.NotNull(user.PhoneVerifiedOn);
  }

  [Fact(DisplayName = "It should not save the user when the unique name is already used.")]
  public async Task Given_UniqueNameConflict_When_HandleAsync_Then_NotSaved()
  {
    User user = new UserBuilder().WithUniqueName("guest").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _userManager.Setup(x => x.EnsureUniqueAsync(user, _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(realmId: null, User.EntityType, user.Id, _faker.Random.Guid(), "admin", nameof(User.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new UpdateUserCommand(user.Id, new UpdateUserPayload { UniqueName = "admin" }), _cancellationToken));

    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz_");
}
