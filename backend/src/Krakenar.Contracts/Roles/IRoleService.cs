using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Roles;

public interface IRoleService
{
  Task<CreateOrReplaceRoleResult> CreateOrReplaceAsync(CreateOrReplaceRolePayload payload, IRequestContext? context = null);
  Task<RoleDto?> DeleteAsync(Guid id, IRequestContext? context = null);
  Task<RoleDto?> ReadAsync(Guid? id = null, string? uniqueName = null, IRequestContext? context = null);
  Task<SearchResults<RoleDto>> SearchAsync(SearchRolesPayload payload, IRequestContext? context = null);
  Task<RoleDto?> UpdateAsync(Guid id, UpdateRolePayload payload, IRequestContext? context = null);
}
