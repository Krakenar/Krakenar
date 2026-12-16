using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Tokens;
using Krakenar.Contracts.Users;
using Krakenar.Web.Models.Authentication;
using Krakenar.Web.Settings;
using Logitar.Security.Claims;

namespace Krakenar.Web.Authentication;

public interface IOpenAuthenticationService
{
  Task<TokenResponse> GetTokenResponseAsync(SessionDto session, CancellationToken cancellationToken = default);
  Task<TokenResponse> GetTokenResponseAsync(UserDto user, CancellationToken cancellationToken = default);

  Task<UserDto> GetUserAsync(string accessToken, CancellationToken cancellationToken = default);
}

internal sealed class OpenAuthenticationService : IOpenAuthenticationService
{
  #region TODO(fpion): refactor
  private readonly AuthenticationSettings _authenticationSettings;
  private readonly AccessTokenSettings _accessTokenSettings;
  private readonly ITokenService _tokenService;
  #endregion

  public OpenAuthenticationService(AuthenticationSettings authenticationSettings, ITokenService tokenService)
  {
    _authenticationSettings = authenticationSettings;
    _accessTokenSettings = authenticationSettings.AccessToken;
    _tokenService = tokenService;
  }

  public async Task<TokenResponse> GetTokenResponseAsync(SessionDto session, CancellationToken cancellationToken)
  {
    CreateTokenPayload payload = GetCreateTokenPayload(session.User, session);
    return await GetTokenResponseAsync(payload, session.RefreshToken, cancellationToken);
  }
  public async Task<TokenResponse> GetTokenResponseAsync(UserDto user, CancellationToken cancellationToken)
  {
    CreateTokenPayload payload = GetCreateTokenPayload(user);
    return await GetTokenResponseAsync(payload, refreshToken: null, cancellationToken);
  }
  private CreateTokenPayload GetCreateTokenPayload(UserDto user, SessionDto? session = null)
  {
    CreateTokenPayload payload = new()
    {
      LifetimeSeconds = _accessTokenSettings.LifetimeSeconds,
      Type = _accessTokenSettings.Type,
      Subject = user.Id.ToString()
    };

    DateTime? authenticationTime = session?.CreatedOn ?? user.AuthenticatedOn;
    if (authenticationTime.HasValue)
    {
      Claim claim = ClaimHelper.Create(Rfc7519ClaimNames.AuthenticationTime, authenticationTime.Value);
      payload.Claims.Add(new ClaimDto(claim.Type, claim.Value, claim.ValueType));
    }

    foreach (RoleDto role in user.Roles)
    {
      payload.Claims.Add(new ClaimDto(Rfc7519ClaimNames.Roles, role.UniqueName));
    }

    if (session is not null)
    {
      payload.Claims.Add(new ClaimDto(Rfc7519ClaimNames.SessionId, session.Id.ToString()));
    }

    return payload;
  }
  private async Task<TokenResponse> GetTokenResponseAsync(CreateTokenPayload payload, string? refreshToken, CancellationToken cancellationToken)
  {
    CreatedToken access = await _tokenService.CreateAsync(payload, new RequestOptions(cancellationToken));

    TokenResponse response = new(Schemes.Bearer, access.Token)
    {
      ExpiresIn = _accessTokenSettings.LifetimeSeconds,
      RefreshToken = refreshToken
    };
    return response;
  }

  public async Task<UserDto> GetUserAsync(string accessToken, CancellationToken cancellationToken)
  {
    ValidateTokenPayload payload = new(accessToken)
    {
      Type = _accessTokenSettings.Type
    };
    ValidatedToken validatedToken = await _tokenService.ValidateAsync(payload, new RequestOptions(cancellationToken));

    UserDto user = new();

    if (!string.IsNullOrWhiteSpace(validatedToken.Subject))
    {
      user.Id = Guid.Parse(validatedToken.Subject);
    }

    Guid? sessionId = null;
    foreach (ClaimDto claim in validatedToken.Claims)
    {
      switch (claim.Name)
      {
        case Rfc7519ClaimNames.AuthenticationTime:
          Claim authenticationTime = new Claim(claim.Name, claim.Value, claim.Type);
          user.AuthenticatedOn = ClaimHelper.ExtractDateTime(authenticationTime);
          break;
        case Rfc7519ClaimNames.Roles:
          user.Roles.Add(new RoleDto
          {
            UniqueName = claim.Value
          });
          break;
        case Rfc7519ClaimNames.SessionId:
          sessionId = Guid.Parse(claim.Value);
          break;
      }
    }
    if (sessionId.HasValue)
    {
      SessionDto session = new()
      {
        Id = sessionId.Value,
        User = user,
        IsActive = true
      };
      if (user.AuthenticatedOn.HasValue)
      {
        session.CreatedOn = user.AuthenticatedOn.Value;
        session.UpdatedOn = user.AuthenticatedOn.Value;
      }
      user.Sessions.Add(session);
    }

    return user;
  }
}
