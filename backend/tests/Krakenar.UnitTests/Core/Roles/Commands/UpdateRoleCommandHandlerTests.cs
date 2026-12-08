using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();
  private readonly FakeUniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly UpdateRoleCommandHandler _handler;
  private readonly ActingParty _party;

  public UpdateRoleCommandHandlerTests()
  {
    _handler = new UpdateRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object,
      _roleQuerier.Object,
      _roleRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _roleManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Role>(), _cancellationToken)).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((Role?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the role was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(id, new UpdateRolePayload()), _cancellationToken));

    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the role.")]
  public async Task Given_Role_When_HandleAsync_Then_Updated()
  {
    string originalKey = Key();
    Role role = new RoleBuilder()
      .WithUniqueName("guest")
      .WithParty(_party)
      .WithDisplayName("Guest")
      .WithCustomAttribute(originalKey, bool.FalseString)
      .Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);

    string displayName = _faker.Commerce.Department().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    string key = Key();
    string value = _faker.Commerce.Product();
    UpdateRolePayload payload = new()
    {
      UniqueName = "admin",
      DisplayName = new Optional<string>($"  {displayName}  "),
      Description = new Optional<string>($"  {description}  "),
      CustomAttributes = [new CustomAttributeDto(key, value)]
    };
    RoleDto dto = new()
    {
      Id = role.Id,
      UniqueName = payload.UniqueName
    };
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    RoleDto? result = await _handler.HandleAsync(new UpdateRoleCommand(role.Id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("admin", role.UniqueName);
    Assert.Equal("ADMIN", role.UniqueNameNormalized);
    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(role.CustomAttributes);
    Assert.Equal(value, Assert.Single(customAttributes).Value);
    Assert.Equal(key, Assert.Single(customAttributes).Key);

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, role, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.EnsureUniqueAsync(role, _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.Update(role), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should keep the role unchanged when the payload does not request a change.")]
  public async Task Given_BlankChanges_When_HandleAsync_Then_RoleUnchanged()
  {
    string displayName = _faker.Commerce.Department().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    Role role = new RoleBuilder()
      .WithUniqueName("admin")
      .WithDisplayName(displayName)
      .WithDescription(description)
      .Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(new RoleDto { Id = role.Id });

    UpdateRolePayload payload = new()
    {
      UniqueName = "   ",
      DisplayName = null,
      Description = null,
      CustomAttributes = null
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateRoleCommand(role.Id, payload), _cancellationToken));

    Assert.Equal("admin", role.UniqueName);
    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);
    Assert.Null(role.CustomAttributes);
    _roleRepository.Verify(x => x.Update(role), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "admin!",
      DisplayName = new Optional<string>(_faker.Random.String2(999)),
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(_faker.Random.Guid(), payload), _cancellationToken));

    Assert.Equal(4, exception.Errors.Count());
    Assert.Contains(exception.Errors, e => e.ErrorCode == "AllowedCharactersValidator" && e.PropertyName == "UniqueName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "DisplayName.Value");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "CustomAttributes[0].Value");
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not update the role when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotUpdated()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").WithParty(_party).Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, role, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, role.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(role.Id, new UpdateRolePayload { UniqueName = "guest" }), _cancellationToken));

    Assert.Equal("admin", role.UniqueName);
    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should clear text and custom attributes when the payload asks to.")]
  public async Task Given_ClearingPayload_When_HandleAsync_Then_Cleared()
  {
    Role role = new RoleBuilder()
      .WithUniqueName("admin")
      .WithDisplayName(_faker.Commerce.Department().Trim())
      .WithDescription(_faker.Lorem.Sentence().Trim())
      .WithCustomAttribute(Key(), _faker.Random.AlphaNumeric(4))
      .Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(new RoleDto { Id = role.Id });
    UpdateRolePayload payload = new()
    {
      UniqueName = null,
      DisplayName = new Optional<string>("   "),
      Description = new Optional<string>(string.Empty),
      CustomAttributes = []
    };

    Assert.NotNull(await _handler.HandleAsync(new UpdateRoleCommand(role.Id, payload), _cancellationToken));

    Assert.Equal("admin", role.UniqueName);
    Assert.Null(role.DisplayName);
    Assert.Null(role.Description);
    Assert.Null(role.CustomAttributes);
  }

  [Fact(DisplayName = "It should reject duplicate custom attribute keys before loading the role.")]
  public async Task Given_DuplicateCustomAttributes_When_HandleAsync_Then_ValidationException()
  {
    UpdateRolePayload payload = new()
    {
      CustomAttributes = [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(_faker.Random.Guid(), payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "CustomAttributesValidator" && e.PropertyName == "CustomAttributes");
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the role when the unique name is already used.")]
  public async Task Given_UniqueNameConflict_When_HandleAsync_Then_NotSaved()
  {
    Role role = new RoleBuilder().WithUniqueName("guest").WithDisplayName(_faker.Commerce.Department().Trim()).Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _roleManager.Setup(x => x.EnsureUniqueAsync(role, _cancellationToken))
      .ThrowsAsync(new UniqueNameAlreadyUsedException(realmId: null, Role.EntityType, role.Id, _faker.Random.Guid(), "admin", nameof(Role.UniqueName)));

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(role.Id, new UpdateRolePayload { UniqueName = "admin", DisplayName = new Optional<string>("Other") }), _cancellationToken));

    _roleRepository.Verify(x => x.Update(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(_faker.Random.Guid(), null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
