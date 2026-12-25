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
