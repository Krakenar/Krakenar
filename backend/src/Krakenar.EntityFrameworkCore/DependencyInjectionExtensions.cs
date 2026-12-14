using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Actors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.EntityFrameworkCore.Repositories;
using Krakenar.Infrastructure;
using Krakenar.Infrastructure.Actors;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.EntityFrameworkCore;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarEntityFrameworkCore(this IServiceCollection services)
  {
    return services
      .AddQueriers()
      .AddRepositories()
      .AddScoped<IActorService, ActorService>()
      .AddScoped<IEventStore, EventStore>();
  }

  private static IServiceCollection AddQueriers(this IServiceCollection services)
  {
    return services
      .AddScoped<IRoleQuerier, RoleQuerier>();
  }

  private static IServiceCollection AddRepositories(this IServiceCollection services)
  {
    return services
      .AddScoped<IRealmRepository, RealmRepository>()
      .AddScoped<IRoleRepository, RoleRepository>();
  }
}
