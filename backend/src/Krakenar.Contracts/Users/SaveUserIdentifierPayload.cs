namespace Krakenar.Contracts.Users;

public record SaveUserIdentifierPayload
{
  // TODO(fpion): Key?
  public string Value { get; set; } = string.Empty;

  public SaveUserIdentifierPayload()
  {
  }

  public SaveUserIdentifierPayload(string value)
  {
    Value = value;
  }
}
