namespace Krakenar.Contracts.Passwords;

public interface IOneTimePasswordService
{
  Task<OneTimePasswordDto> CreateAsync(CreateOneTimePasswordPayload payload, IRequestOptions? options = null);
  Task<OneTimePasswordDto?> ReadAsync(Guid id, IRequestOptions? options = null);
  Task<OneTimePasswordDto> ValidateAsync(Guid id, ValidateOneTimePasswordPayload payload, IRequestOptions? options = null);
}
