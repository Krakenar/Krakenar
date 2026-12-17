# Integration Test Examples

## Class skeleton

```csharp
using Krakenar.Contracts.Roles;
using Krakenar.Core.Roles;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Roles;

[Trait(Traits.Category, Categories.Integration)]
public class RoleIntegrationTests : IntegrationTests
{
  private readonly IRoleRepository _roleRepository;
  private readonly IRoleService _roleService;

  private Role _role = null!;

  public RoleIntegrationTests()
  {
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _roleService = ServiceProvider.GetRequiredService<IRoleService>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _role = new RoleBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName("admin")
      .Build();
    await _roleRepository.SaveAsync(_role);
  }
}
```

Use the current builders and constructors. v3 `Role` takes `RoleId`, unique name, timestamp, and party. Do not copy V2 constructor signatures.

## Success

```csharp
[Fact(DisplayName = "It should create a new role.")]
public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
{
  CreateOrReplaceRolePayload payload = new()
  {
    UniqueName = "editor",
    DisplayName = " Editor ",
    Description = "  This is the role for document editors.  "
  };

  Guid id = Guid.NewGuid();
  CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id);
  Assert.True(result.Created);

  RoleDto? role = result.Role;
  Assert.NotNull(role);
  Assert.Equal(id, role.Id);
  Assert.Equal(payload.UniqueName, role.UniqueName);
  Assert.Equal(payload.DisplayName.Trim(), role.DisplayName);
  Assert.Equal(payload.Description.Trim(), role.Description);
}
```

```csharp
[Fact(DisplayName = "It should return the correct search results.")]
public async Task Given_Roles_When_Search_Then_CorrectResults()
{
  SearchRolesPayload payload = new()
  {
    Ids = [_role.EntityId],
    Offset = 0,
    Limit = 1
  };

  SearchResults<RoleDto> results = await _roleService.SearchAsync(payload);
  Assert.Equal(1, results.Total);
  Assert.Equal(_role.EntityId, Assert.Single(results.Items).Id);
}
```

Use the current `SearchPayload` shape: `Offset`, `Limit`, `Search`, `Sort`.

## Persistence-dependent failure

```csharp
[Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when a unique name conflict occurs.")]
public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
{
  CreateOrReplaceRolePayload payload = new()
  {
    UniqueName = _role.UniqueName.Value
  };
  Guid id = Guid.NewGuid();

  UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
    async () => await _roleService.CreateOrReplaceAsync(payload, id));
  Assert.Equal(id, exception.EntityId);
  Assert.Equal(_role.EntityId, exception.ConflictId);
  Assert.Equal(payload.UniqueName, exception.UniqueName);
}
```

```csharp
[Fact(DisplayName = "It should throw TooManyResultsException when multiple roles were read.")]
public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
{
  Role editor = new RoleBuilder()
    .WithRealm(Context.Realm!)
    .WithUniqueName("editor")
    .Build();
  await _roleRepository.SaveAsync(editor);

  TooManyResultsException<RoleDto> exception = await Assert.ThrowsAsync<TooManyResultsException<RoleDto>>(
    async () => await _roleService.ReadAsync(_role.EntityId, editor.UniqueName.Value));
  Assert.Equal(1, exception.ExpectedCount);
  Assert.Equal(2, exception.ActualCount);
}
```

## Persistence assertion after delete

```csharp
[Fact(DisplayName = "It should delete the role.")]
public async Task Given_Role_When_Delete_Then_Deleted()
{
  RoleDto? role = await _roleService.DeleteAsync(_role.EntityId);
  Assert.NotNull(role);
  Assert.Equal(_role.EntityId, role.Id);

  KrakenarContext database = ServiceProvider.GetRequiredService<KrakenarContext>();
  Assert.Empty(await database.Roles.AsNoTracking().Where(x => x.StreamId == _role.Id.Value).ToArrayAsync());
}
```

Assert join-table or child-row cleanup in the same test when the module owns that side effect.

## Cases to skip

```csharp
// Unit test: empty unique name, invalid characters, payload validator.
// Integration test: unique name already stored in PostgreSQL for the same realm.
```
