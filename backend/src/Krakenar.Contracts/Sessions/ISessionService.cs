using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Sessions;

public interface ISessionService
{
  Task<SessionDto> CreateAsync(CreateSessionPayload payload, IRequestOptions? options = null);
  Task<SessionDto?> ReadAsync(Guid id, IRequestOptions? options = null);
  Task<SessionDto> RenewAsync(RenewSessionPayload payload, IRequestOptions? options = null);
  Task<SearchResults<SessionDto>> SearchAsync(SearchSessionsPayload payload, IRequestOptions? options = null);
  Task<SessionDto> SignInAsync(SignInSessionPayload payload, IRequestOptions? options = null);
  Task<SessionDto> SignOutAsync(Guid id, IRequestOptions? options = null);
}
