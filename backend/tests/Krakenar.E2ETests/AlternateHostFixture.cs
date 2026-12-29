namespace Krakenar;

public sealed class AlternateHostFixture : IAsyncLifetime
{
  internal AlternateHost Host { get; private set; } = null!;

  public async Task InitializeAsync()
  {
    Host = await AlternateHost.StartAsync();
  }

  public async Task DisposeAsync()
  {
    if (Host is not null)
    {
      await Host.DisposeAsync();
    }
  }
}

[CollectionDefinition(nameof(AlternateHostCollection))]
public sealed class AlternateHostCollection : ICollectionFixture<AlternateHostFixture>;

public sealed class ConfigurationHostFixture : IAsyncLifetime
{
  internal AlternateHost Host { get; private set; } = null!;

  public async Task InitializeAsync()
  {
    Host = await AlternateHost.StartAsync(new AlternateHostOptions
    {
      Title = "Krakenar Console",
      Version = "3.1.4",
      BasePath = "console",
      EnableBasicAuthentication = false,
      EnableSwagger = false,
      ExposeErrorDetail = true,
      CorsAllowAnyOrigin = true,
      CorsAllowedOrigin = null,
      CorsAllowCredentials = false
    });
  }

  public async Task DisposeAsync()
  {
    if (Host is not null)
    {
      await Host.DisposeAsync();
    }
  }
}

[CollectionDefinition(nameof(ConfigurationHostCollection))]
public sealed class ConfigurationHostCollection : ICollectionFixture<ConfigurationHostFixture>;

public sealed class CorsRestrictedHostFixture : IAsyncLifetime
{
  internal AlternateHost Host { get; private set; } = null!;

  public async Task InitializeAsync()
  {
    Host = await AlternateHost.StartAsync(new AlternateHostOptions
    {
      CorsAllowAnyOrigin = false,
      CorsAllowedOrigin = AlternateHost.AllowedOrigin,
      CorsAllowAnyMethod = false,
      CorsAllowedMethods = ["GET"],
      CorsAllowAnyHeader = false,
      CorsAllowedHeaders = ["authorization"],
      CorsAllowCredentials = true
    });
  }

  public async Task DisposeAsync()
  {
    if (Host is not null)
    {
      await Host.DisposeAsync();
    }
  }
}

[CollectionDefinition(nameof(CorsRestrictedHostCollection))]
public sealed class CorsRestrictedHostCollection : ICollectionFixture<CorsRestrictedHostFixture>;

public sealed class TransportSecurityHostFixture : IAsyncLifetime
{
  internal AlternateHost Host { get; private set; } = null!;

  public async Task InitializeAsync()
  {
    Host = await AlternateHost.StartAsync(new AlternateHostOptions
    {
      HstsEnabled = false,
      RefreshTokenHttpOnly = false,
      RefreshTokenSecure = false,
      ForwardedKnownProxies = ["203.0.113.50"]
    });
  }

  public async Task DisposeAsync()
  {
    if (Host is not null)
    {
      await Host.DisposeAsync();
    }
  }
}

[CollectionDefinition(nameof(TransportSecurityHostCollection))]
public sealed class TransportSecurityHostCollection : ICollectionFixture<TransportSecurityHostFixture>;
