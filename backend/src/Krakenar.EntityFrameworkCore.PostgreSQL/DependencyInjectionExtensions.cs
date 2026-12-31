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
    DatabaseSettings settings = DatabaseSettings.Initialize(configuration);
    return services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Trim(), settings);
  }
  public static IServiceCollection AddKrakenarEntityFrameworkCorePostgreSQL(this IServiceCollection services, string connectionString, DatabaseSettings settings)
  {
    NpgsqlConnectionStringBuilder builder = new(connectionString)
    {
      Timeout = settings.ConnectionTimeoutSeconds,
      CommandTimeout = settings.CommandTimeoutSeconds
    };
    return services.AddDbContext<KrakenarContext>(options => options.UseNpgsql(builder.ConnectionString, npgsql =>
    {
      npgsql.MigrationsAssembly("Krakenar.EntityFrameworkCore.PostgreSQL");
      npgsql.CommandTimeout(settings.CommandTimeoutSeconds);
    }));
  }
}
