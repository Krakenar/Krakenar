using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Users;

public interface IUserService
{
  Task<UserDto?> AssignAsync(Guid id, string role, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> AuthenticateAsync(AuthenticateUserPayload payload, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> ChangePasswordAsync(Guid id, ChangeUserPasswordPayload payload, CancellationToken cancellationToken = default); // TODO(fpion): null or exception?
  Task<CreateOrReplaceUserResult> CreateOrReplaceAsync(CreateOrReplaceUserPayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<UserDto?> DeleteAsync(Guid id, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> DisableAsync(Guid id, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> EnableAsync(Guid id, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> ReadAsync(Guid? id = null, string? uniqueName = null, CustomIdentifierDto? customIdentifier = null, IRequestOptions? options = null);
  Task<UserDto?> RemoveIdentifierAsync(Guid id, string key, CancellationToken cancellationToken = default); // TODO(fpion): null or exception?
  Task<UserDto?> ResetPasswordAsync(Guid id, ResetUserPasswordPayload payload, CancellationToken cancellationToken = default); // TODO(fpion): null or exception?
  Task<UserDto?> SaveIdentifierAsync(Guid id, string key, SaveUserIdentifierPayload payload, CancellationToken cancellationToken = default); // TODO(fpion): null or exception?
  Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, IRequestOptions? options = null);
  Task<UserDto?> SignOutAsync(Guid id, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> UnassignAsync(Guid id, string role, IRequestOptions? options = null); // TODO(fpion): null or exception?
  Task<UserDto?> UpdateAsync(Guid id, UpdateUserPayload payload, IRequestOptions? options = null); // TODO(fpion): null or exception?
}
