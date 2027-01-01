namespace Krakenar.Web.Extensions;

public static class RequestTimeoutExtensions
{
  public static void UseKrakenarRequestTimeouts(this WebApplication application)
  {
    application.UseRequestTimeouts();
  }
}
