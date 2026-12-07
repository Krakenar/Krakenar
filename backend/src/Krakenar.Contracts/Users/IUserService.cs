using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Users;

public interface IUserService
{
  Task<UserDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options = null);
  Task<UserDto> AuthenticateAsync(AuthenticateUserPayload payload, IRequestOptions? options = null);
  Task<UserDto> ChangePasswordAsync(Guid id, ChangeUserPasswordPayload payload, CancellationToken cancellationToken = default);
  Task<CreateOrReplaceUserResult> CreateOrReplaceAsync(CreateOrReplaceUserPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<UserDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<UserDto> DisableAsync(Guid id, IRequestOptions? options = null);
  Task<UserDto> EnableAsync(Guid id, IRequestOptions? options = null);
  Task<UserDto?> ReadAsync(Guid? id = null, string? uniqueName = null, CustomIdentifierDto? customIdentifier = null, IRequestOptions? options = null);
  Task<UserDto> RemoveIdentifierAsync(Guid id, string key, CancellationToken cancellationToken = default);
  Task<UserDto> ResetPasswordAsync(Guid id, ResetUserPasswordPayload payload, CancellationToken cancellationToken = default);
  Task<UserDto> SaveIdentifierAsync(Guid id, string key, SaveUserIdentifierPayload payload, CancellationToken cancellationToken = default);
  Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, IRequestOptions? options = null);
  Task<UserDto> SignOutAsync(Guid id, IRequestOptions? options = null);
  Task<UserDto> UnassignAsync(Guid id, string role, IRequestOptions? options = null);
  Task<UserDto> UpdateAsync(Guid id, UpdateUserPayload payload, IRequestOptions? options = null);
}
