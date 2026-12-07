using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Roles;

public interface IRoleService
{
  Task<CreateOrReplaceRoleResult> CreateOrReplaceAsync(CreateOrReplaceRolePayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<RoleDto?> DeleteAsync(Guid id, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<RoleDto?> ReadAsync(Guid? id = null, string? uniqueName = null, IRequestOptions? options = null);
  Task<SearchResults<RoleDto>> SearchAsync(SearchRolesPayload payload, IRequestOptions? options = null);
  Task<RoleDto?> UpdateAsync(Guid id, UpdateRolePayload payload, IRequestOptions? options = null); // TODO(fpion): null or exception?
}
