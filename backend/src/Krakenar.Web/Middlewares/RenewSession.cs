using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;
using Krakenar.Core;
using Krakenar.Web.Extensions;
using Microsoft.Net.Http.Headers;

namespace Krakenar.Web.Middlewares;

public sealed class RenewSession
{
  private readonly RequestDelegate _next;

  public RenewSession(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context, ISessionService sessionService)
  {
    if (!context.Request.Headers.ContainsKey(HeaderNames.Authorization) && !context.GetSessionId().HasValue)
    {
      if (context.Request.Cookies.TryGetValue(Cookies.RefreshToken, out string? refreshToken) && refreshToken is not null)
      {
        try
        {
          RenewSessionPayload payload = new(refreshToken, context.GetSessionCustomAttributes());
          SessionDto session = await sessionService.RenewAsync(payload, new RequestOptions(context.RequestAborted));
          context.SignIn(session);
        }
        catch (UnauthorizedException)
        {
          context.Response.Cookies.Delete(Cookies.RefreshToken);
        }
      }
    }

    await _next(context);
  }
}
