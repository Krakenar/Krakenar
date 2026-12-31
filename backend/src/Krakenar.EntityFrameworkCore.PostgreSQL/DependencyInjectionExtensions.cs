using Krakenar.Infrastructure;
using Logitar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Krakenar.EntityFrameworkCore.PostgreSQL;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarEntityFrameworkCorePostgreSQL(this IServiceCollection services, IConfiguration configuration)
  {
    string? connectionString = EnvironmentHelper.TryGetString("POSTGRESQLCONNSTR_Krakenar") ?? configuration.GetConnectionString("PostgreSQL");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
      throw new ArgumentException($"The connection string for the database provider '{DatabaseProvider.EntityFrameworkCorePostgreSQL}' was not found.", nameof(configuration));
    }
    return services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Trim(), TimeoutSettings.Initialize(configuration));
  }
  public static IServiceCollection AddKrakenarEntityFrameworkCorePostgreSQL(this IServiceCollection services, string connectionString)
    => services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString, TimeoutSettings.Initialize());
  public static IServiceCollection AddKrakenarEntityFrameworkCorePostgreSQL(this IServiceCollection services, string connectionString, TimeoutSettings timeouts)
  {
    NpgsqlConnectionStringBuilder builder = new(connectionString)
    {
      Timeout = timeouts.DatabaseConnectionSeconds,
      CommandTimeout = timeouts.DatabaseCommandSeconds
    };

    return services.AddDbContext<KrakenarContext>(options => options.UseNpgsql(builder.ConnectionString, npgsql =>
    {
      npgsql.MigrationsAssembly("Krakenar.EntityFrameworkCore.PostgreSQL");
      npgsql.CommandTimeout(timeouts.DatabaseCommandSeconds);
    }));
  }
}
