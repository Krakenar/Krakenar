namespace Krakenar.Contracts.Sessions;

public record RenewSessionPayload
{
  public string RefreshToken { get; set; } = string.Empty;

  public List<CustomAttributeDto> CustomAttributes { get; set; } = [];

  public RenewSessionPayload()
  {
  }

  public RenewSessionPayload(string refreshToken, IEnumerable<CustomAttributeDto>? customAttributes = null)
  {
    RefreshToken = refreshToken;

    if (customAttributes is not null)
    {
      CustomAttributes.AddRange(customAttributes);
    }
  }
}
