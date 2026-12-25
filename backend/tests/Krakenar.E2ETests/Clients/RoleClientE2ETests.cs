using Krakenar.Client.Roles;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class RoleClientE2ETests : E2ETests
{
  public RoleClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Roles should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    RoleClient roles = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("867002d9-68ae-409c-9bb3-ba1cbc14a7ff");
    RoleDto? role = await roles.ReadAsync(id, uniqueName: null, RequestOptions);

    CreateOrReplaceRolePayload createOrReplaceRole = new("admin");
    CreateOrReplaceRoleResult roleResult = await roles.CreateOrReplaceAsync(createOrReplaceRole, id, RequestOptions);
    Assert.Equal(roleResult.Created, role is null);
    role = roleResult.Role;
    Assert.NotNull(role);
    Assert.Equal(id, role.Id);
    Assert.Equal(createOrReplaceRole.UniqueName, role.UniqueName);

    UpdateRolePayload updateRole = new()
    {
      DisplayName = new Optional<string>(" Administrator "),
      CustomAttributes = new Dictionary<string, string>
      {
        ["manage_api"] = bool.TrueString
      }
    };
    role = await roles.UpdateAsync(id, updateRole, RequestOptions);
    Assert.NotNull(role);
    Assert.Equal(createOrReplaceRole.UniqueName, role.UniqueName);
    Assert.Equal(updateRole.DisplayName.Value?.Trim(), role.DisplayName);
    Assert.NotNull(updateRole.CustomAttributes);
    Assert.Equal(updateRole.CustomAttributes.Count, role.CustomAttributes.Count);
    foreach (KeyValuePair<string, string> customAttribute in updateRole.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value, role.CustomAttributes[customAttribute.Key]);
    }

    role = await roles.ReadAsync(id: null, role.UniqueName, RequestOptions);
    Assert.NotNull(role);
    Assert.Equal(id, role.Id);

    CreateOrReplaceRolePayload createRole = new("moderator")
    {
      DisplayName = "Moderator"
    };
    CreateOrReplaceRoleResult created = await roles.CreateOrReplaceAsync(createRole, id: null, RequestOptions);
    Assert.True(created.Created);
    RoleDto createdRole = created.Role;
    Assert.NotEqual(id, createdRole.Id);
    Assert.Equal(createRole.UniqueName, createdRole.UniqueName);

    SearchRolesPayload searchRoles = new()
    {
      Ids = [role.Id, createdRole.Id],
      Search = new TextSearch(["tor$"]),
      Limit = 2
    };
    SearchResults<RoleDto> results = await roles.SearchAsync(searchRoles, RequestOptions);
    Assert.Equal(2, results.Total);
    Assert.Equal(2, results.Items.Count);
    Assert.Contains(results.Items, item => item.Id == role.Id);
    Assert.Contains(results.Items, item => item.Id == createdRole.Id);

    RoleDto deleted = await roles.DeleteAsync(createdRole.Id, RequestOptions);
    Assert.Equal(createdRole.Id, deleted.Id);
  }
}
