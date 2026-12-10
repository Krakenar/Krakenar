namespace Krakenar.Contracts.Tokens;

public interface ITokenService
{
  Task<CreatedToken> CreateAsync(CreateTokenPayload payload, IRequestOptions? options = null);
  Task<ValidatedToken> ValidateAsync(ValidateTokenPayload payload, IRequestOptions? options = null);
}
