using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();
  private readonly FakeUniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly CreateOrReplaceRoleCommandHandler _handler;
  private readonly ActingParty _party;
  private readonly Realm _realm;

  public CreateOrReplaceRoleCommandHandlerTests()
  {
    _handler = new CreateOrReplaceRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object,
      _roleQuerier.Object,
      _roleRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _realm = new RealmBuilder().WithId(_faker.Random.Guid()).WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns(_realm);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _roleManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Role>(), _cancellationToken)).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((Role?)null);
  }

  [Theory(DisplayName = "It should create a new role.")]
  [InlineData(null)]
  [InlineData("73a33b25-91cf-4d70-9868-19a42473aecb")]
  public async Task Given_NotExists_When_HandleAsync_Then_Created(string? idValue)
  {
    Guid? id = idValue is null ? null : Guid.Parse(idValue);
    CreateOrReplaceRolePayload payload = Payload();
    RoleDto dto = Dto();
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Role>(), _cancellationToken)).ReturnsAsync(dto);

    Role? created = null;
    _roleRepository.Setup(x => x.Add(It.IsAny<Role>())).Callback<Role>(role => created = role);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, id), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Role);
    Assert.NotNull(created);
    Assert.Same(_realm, created.Realm);
    Assert.Equal(payload.UniqueName, created.UniqueName);
    Assert.Equal(payload.DisplayName!.Trim(), created.DisplayName);
    Assert.Equal(payload.Description!.Trim(), created.Description);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), CustomAttributesHelper.Decode(created.CustomAttributes)[payload.CustomAttributes[0].Key]);
    Assert.Equal(_party.Principal.GetActorId(), created.CreatedBy);
    if (id.HasValue)
    {
      Assert.Equal(id.Value, created.Id);
      _roleRepository.Verify(x => x.LoadAsync(id.Value, _cancellationToken), Times.Once);
    }
    else
    {
      Assert.NotEqual(Guid.Empty, created.Id);
      _roleRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRole, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.EnsureUniqueAsync(created, _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.Add(created), Times.Once);
    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create a role without a realm.")]
  public async Task Given_NoRealm_When_HandleAsync_Then_CreatedWithoutRealm()
  {
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    CreateOrReplaceRolePayload payload = Payload();
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Role>(), _cancellationToken)).ReturnsAsync(Dto());
    Role? created = null;
    _roleRepository.Setup(x => x.Add(It.IsAny<Role>())).Callback<Role>(role => created = role);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.Null(created.Realm);
    Assert.Null(created.RealmId);
  }

  [Fact(DisplayName = "It should replace an existing role.")]
  public async Task Given_Found_When_HandleAsync_Then_Replaced()
  {
    Role role = new RoleBuilder()
      .WithUniqueName("guest")
      .WithRealm(_realm)
      .WithParty(_party)
      .WithDisplayName("Guest")
      .WithCustomAttribute("manage_api", bool.FalseString)
      .Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);

    CreateOrReplaceRolePayload payload = Payload();
    payload.UniqueName = "admin";
    RoleDto dto = Dto();
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, role.Id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Role);
    Assert.Equal(payload.UniqueName, role.UniqueName);
    Assert.Equal(payload.DisplayName!.Trim(), role.DisplayName);
    Assert.Equal(payload.Description!.Trim(), role.Description);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(role.CustomAttributes);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), customAttributes[payload.CustomAttributes[0].Key]);
    Assert.False(customAttributes.ContainsKey("manage_api") && payload.CustomAttributes[0].Key != "manage_api");

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, role, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.EnsureUniqueAsync(role, _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.Update(role), Times.Once);
    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRolePayload payload = new("invalid!")
    {
      DisplayName = _faker.Random.String2(999),
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken));

    Assert.Equal(4, exception.Errors.Count());
    Assert.Contains(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator" && e.PropertyName == "UniqueName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "DisplayName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "CustomAttributes[0].Value");
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the role when the unique name is already used.")]
  public async Task Given_UniqueNameConflict_When_HandleAsync_Then_NotSaved()
  {
    _roleManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Role>(), _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(_realm.Id, Role.EntityType, _faker.Random.Guid(), _faker.Random.Guid(), "admin", nameof(Role.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(Payload(), Id: null), _cancellationToken));

    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create a role when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateRole, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateRole, entity: null, _realm.Id));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(Payload(), Id: null), _cancellationToken));

    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "It should reject an empty or white-space unique name.")]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_BlankUniqueName_When_HandleAsync_Then_ValidationException(string uniqueName)
  {
    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(new CreateOrReplaceRolePayload(uniqueName), Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "UniqueName");
    if (uniqueName.Trim().Length == 0 && uniqueName.Length > 0)
    {
      Assert.Contains(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator" && e.PropertyName == "UniqueName");
    }

    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a unique name and a display name at the maximum length.")]
  public async Task Given_MaximumLength_When_HandleAsync_Then_Created()
  {
    string uniqueName = _faker.Random.String2(byte.MaxValue, "abcdefghijklmnopqrstuvwxyz");
    string displayName = _faker.Random.String2(byte.MaxValue, "abcdefghijklmnopqrstuvwxyz");
    CreateOrReplaceRolePayload payload = new(uniqueName)
    {
      DisplayName = displayName
    };
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Role>(), _cancellationToken)).ReturnsAsync(Dto());
    Role? created = null;
    _roleRepository.Setup(x => x.Add(It.IsAny<Role>())).Callback<Role>(role => created = role);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.Equal(uniqueName, created.UniqueName);
    Assert.Equal(displayName, created.DisplayName);
  }

  [Fact(DisplayName = "It should reject a unique name that is one character over the maximum length.")]
  public async Task Given_UniqueNameTooLong_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRolePayload payload = new(_faker.Random.String2(byte.MaxValue + 1, "abcdefghijklmnopqrstuvwxyz"));

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "UniqueName");
    Assert.DoesNotContain(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator");
  }

  [Fact(DisplayName = "It should reject duplicate custom attribute keys before creating the role.")]
  public async Task Given_DuplicateCustomAttributes_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRolePayload payload = new("admin")
    {
      CustomAttributes = [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "CustomAttributesValidator" && e.PropertyName == "CustomAttributes");
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Add(It.IsAny<Role>()), Times.Never);
  }

  [Fact(DisplayName = "It should clear a white-space display name and description.")]
  public async Task Given_WhiteSpaceText_When_HandleAsync_Then_Cleared()
  {
    CreateOrReplaceRolePayload payload = new("admin")
    {
      DisplayName = "   ",
      Description = "\t"
    };
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Role>(), _cancellationToken)).ReturnsAsync(Dto());
    Role? created = null;
    _roleRepository.Setup(x => x.Add(It.IsAny<Role>())).Callback<Role>(role => created = role);

    await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Null(created.DisplayName);
    Assert.Null(created.Description);
  }

  [Fact(DisplayName = "It should replace a role without changing an identical unique name.")]
  public async Task Given_SameUniqueName_When_HandleAsync_Then_Replaced()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").WithRealm(_realm).WithDisplayName("Guest").Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(Dto());
    CreateOrReplaceRolePayload payload = new("admin")
    {
      DisplayName = " Administrator "
    };

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, role.Id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Equal("admin", role.UniqueName);
    Assert.Equal("Administrator", role.DisplayName);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, role, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRole, It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Update(role), Times.Once);
  }

  [Fact(DisplayName = "It should not change the loaded role when replacing it is denied.")]
  public async Task Given_ReplacePermissionDenied_When_HandleAsync_Then_RoleUnchanged()
  {
    Role role = new RoleBuilder().WithUniqueName("guest").WithDisplayName("Guest").Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, role, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, role.GetEntityId(), _realm.Id));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(new CreateOrReplaceRolePayload("admin"), role.Id), _cancellationToken));

    Assert.Equal("guest", role.UniqueName);
    Assert.Equal("Guest", role.DisplayName);
    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the role when the replacement unique name is already used.")]
  public async Task Given_ReplaceConflict_When_HandleAsync_Then_NotSaved()
  {
    Role role = new RoleBuilder().WithUniqueName("guest").WithDisplayName("Guest").Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _roleManager.Setup(x => x.EnsureUniqueAsync(role, _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(realmId: null, Role.EntityType, role.Id, _faker.Random.Guid(), "admin", nameof(Role.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(new CreateOrReplaceRolePayload("admin"), role.Id), _cancellationToken));

    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(null!, Id: null), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private CreateOrReplaceRolePayload Payload()
  {
    string displayName = _faker.Commerce.Department().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    return new CreateOrReplaceRolePayload("admin")
    {
      DisplayName = $"  {displayName}  ",
      Description = $"  {description}  ",
      CustomAttributes = [new CustomAttributeDto(Key(), $"  {_faker.Commerce.Product()}  ")]
    };
  }

  private RoleDto Dto() => new()
  {
    Id = _faker.Random.Guid(),
    UniqueName = _faker.Internet.UserName()
  };

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz_");
}
