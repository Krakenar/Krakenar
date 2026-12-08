namespace Krakenar.Core.Passwords;

public abstract class Password
{
  public const char Separator = ':';

  public abstract string Encode();
  public abstract bool IsMatch(string password);
}
