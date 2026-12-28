namespace Krakenar.Core.Passwords;

public abstract class Password
{
  public const char Separator = ':';
  public const int MaximumLength = 128;

  public abstract string Encode();
  public abstract bool IsMatch(string password);
}
