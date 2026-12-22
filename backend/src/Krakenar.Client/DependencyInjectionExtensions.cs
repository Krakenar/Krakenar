using Krakenar.Client.Realms;
using Krakenar.Contracts.Realms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Client;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarClient(this IServiceCollection services, IConfiguration configuration)
  {
    return services.AddKrakenarClient(KrakenarSettings.Initialize(configuration));
  }
  public static IServiceCollection AddKrakenarClient(this IServiceCollection services, KrakenarSettings settings)
  {
    return services
      .AddHttpClient()
      .AddSingleton(settings)
      .AddSingleton<IRealmService, RealmClient>();
  }
}
