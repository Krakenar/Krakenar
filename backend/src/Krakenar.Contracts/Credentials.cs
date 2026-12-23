namespace Krakenar.Contracts;

public sealed record Credentials(string Username, string Password)
{
  public string Encode() => Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join(':', Username, Password)));
}
