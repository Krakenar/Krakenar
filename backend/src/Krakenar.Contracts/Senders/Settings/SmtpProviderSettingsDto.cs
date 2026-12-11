namespace Krakenar.Contracts.Senders.Settings;

public enum SmtpSecurityMode
{
  None = 0,
  Auto = 1,
  SslOnConnect = 2,
  StartTls = 3,
  StartTlsWhenAvailable = 4
}

public interface ISmtpProviderSettings
{
  string Host { get; }
  ushort Port { get; }
  SmtpSecurityMode Security { get; }
  string Username { get; }
  string Password { get; }
}

public record SmtpProviderSettingsDto : ISmtpProviderSettings
{
  public string Host { get; set; } = string.Empty;
  public ushort Port { get; set; }
  public SmtpSecurityMode Security { get; set; }
  public string Username { get; set; } = string.Empty;
  public string Password { get; set; } = string.Empty;

  public SmtpProviderSettingsDto()
  {
  }

  public SmtpProviderSettingsDto(ISmtpProviderSettings smtp) : this(smtp.Host, smtp.Port, smtp.Security, smtp.Username, smtp.Password)
  {
  }

  public SmtpProviderSettingsDto(string host, ushort port, SmtpSecurityMode security, string username, string password)
  {
    Host = host;
    Port = port;
    Security = security;
    Username = username;
    Password = password;
  }
}
