using Krakenar.Builders;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords;
using Krakenar.Core.Roles;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Krakenar.Cqrs;

[Trait(Traits.Category, Categories.Integration)]
public class CqrsIntegrationTests : IntegrationTests
{
  private readonly ICommandBus _commandBus;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IOneTimePasswordService _oneTimePasswordService;
  private readonly IQueryBus _queryBus;
  private readonly IRoleRepository _roleRepository;
  private readonly IRoleService _roleService;
  private readonly IUserRepository _userRepository;

  public CqrsIntegrationTests()
  {
    _commandBus = ServiceProvider.GetRequiredService<ICommandBus>();
    _oneTimePasswordRepository = ServiceProvider.GetRequiredService<IOneTimePasswordRepository>();
    _oneTimePasswordService = ServiceProvider.GetRequiredService<IOneTimePasswordService>();
    _queryBus = ServiceProvider.GetRequiredService<IQueryBus>();
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _roleService = ServiceProvider.GetRequiredService<IRoleService>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  [Fact(DisplayName = "It should register the transactional command bus and the query bus.")]
  public void Given_ServiceProvider_When_Resolved_Then_CqrsBusesRegistered()
  {
    Assert.IsType<TransactionalCommandBus>(_commandBus);
    Assert.IsType<QueryBus>(_queryBus);
  }

  [Fact(DisplayName = "It should persist a command result through the command bus.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Persisted()
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = "editor",
      DisplayName = " Editor "
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);
    Assert.Equal(id, result.Role.Id);
    Assert.Equal("editor", result.Role.UniqueName);
    Assert.Equal("Editor", result.Role.DisplayName);

    Role? persisted = await _roleRepository.LoadAsync("editor");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.Equal("Editor", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should return a query result through the query bus.")]
  public async Task Given_Role_When_Read_Then_RoleReturned()
  {
    RoleDto created = await CreateRoleAsync("editor", "Editor");

    RoleDto? byId = await _roleService.ReadAsync(created.Id);
    RoleDto? byName = await _roleService.ReadAsync(uniqueName: "editor");

    Assert.NotNull(byId);
    Assert.NotNull(byName);
    Assert.Equal(created.Id, byId.Id);
    Assert.Equal(created.Id, byName.Id);
    Assert.Equal("editor", byId.UniqueName);
    Assert.Equal("Editor", byName.DisplayName);
  }

  [Fact(DisplayName = "It should return search results through the query bus.")]
  public async Task Given_Roles_When_Search_Then_CorrectResults()
  {
    RoleDto editor = await CreateRoleAsync("editor");
    RoleDto moderator = await CreateRoleAsync("moderator");

    SearchResults<RoleDto> results = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Ids = [editor.Id, moderator.Id],
      Sort = [new SortOption<RoleSort>(RoleSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 1
    });

    Assert.Equal(2, results.Total);
    Assert.Equal(editor.Id, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException without wrapping the command exception.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UnwrappedConflict()
  {
    RoleDto existing = await CreateRoleAsync("editor");
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.CreateOrReplaceAsync(new CreateOrReplaceRolePayload { UniqueName = "editor" }, id));

    Assert.Equal(id, exception.Data["EntityId"]);
    Assert.Equal(existing.Id, exception.Data["ConflictId"]);
    Assert.IsNotType<TargetInvocationException>(exception);
    Assert.Null(await _roleRepository.LoadAsync(new RoleId(Context.RealmId, id)));
  }

  [Fact(DisplayName = "It should rollback the transaction when a command fails after a uniqueness conflict.")]
  public async Task Given_UniqueNameConflict_When_Replace_Then_OriginalPersisted()
  {
    RoleDto admin = await CreateRoleAsync("administrator", "Administrator");
    RoleDto editor = await CreateRoleAsync("editor", "Editor");

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.CreateOrReplaceAsync(new CreateOrReplaceRolePayload
      {
        UniqueName = editor.UniqueName,
        DisplayName = "Changed"
      }, admin.Id));
    Assert.Equal(admin.Id, exception.Data["EntityId"]);
    Assert.Equal(editor.Id, exception.Data["ConflictId"]);

    Role? persisted = await _roleRepository.LoadAsync(new RoleId(Context.RealmId, admin.Id));
    Assert.NotNull(persisted);
    Assert.Equal("administrator", persisted.UniqueName.Value);
    Assert.Equal("Administrator", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should commit the failed one-time password attempt when validation throws IncorrectOneTimePasswordException.")]
  public async Task Given_WrongPassword_When_Validate_Then_AttemptCommitted()
  {
    User user = new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com", isVerified: true))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _userRepository.SaveAsync(user);

    OneTimePasswordDto created = await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = "ada",
      Characters = "0123456789",
      Length = 6,
      MaximumAttempts = 3
    });

    IncorrectOneTimePasswordException exception = await Assert.ThrowsAsync<IncorrectOneTimePasswordException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload("000000")));
    Assert.Equal(created.Id, exception.Data["OneTimePasswordId"]);
    Assert.IsNotType<TargetInvocationException>(exception);

    OneTimePassword? persisted = await _oneTimePasswordRepository.LoadAsync(new OneTimePasswordId(Context.RealmId, created.Id));
    Assert.NotNull(persisted);
    Assert.Equal(1, persisted.AttemptCount);
    Assert.False(persisted.HasValidationSucceeded);
  }

  [Fact(DisplayName = "It should return null when the queried role does not exist.")]
  public async Task Given_UnknownRole_When_Read_Then_NullReturned()
  {
    Assert.Null(await _roleService.ReadAsync(Guid.NewGuid()));
  }

  private async Task<RoleDto> CreateRoleAsync(string uniqueName, string? displayName = null)
  {
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(new CreateOrReplaceRolePayload
    {
      UniqueName = uniqueName,
      DisplayName = displayName
    }, Guid.NewGuid());
    Assert.True(result.Created);
    return result.Role;
  }
}
