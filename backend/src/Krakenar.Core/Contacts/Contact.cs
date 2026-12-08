namespace Krakenar.Core.Contacts;

public abstract class Contact
{
  public bool IsVerified { get; }

  protected Contact(bool isVerified)
  {
    IsVerified = isVerified;
  }
}
