namespace Krakenar.Core.Passwords;

public abstract class Password
{
  public abstract string Encode();
  public abstract bool IsMatch(string password);
}
