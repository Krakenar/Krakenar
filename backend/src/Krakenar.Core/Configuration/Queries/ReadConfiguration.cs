using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Configuration.Queries;

public sealed record ReadConfigurationQuery : IQuery<ConfigurationDto>;

internal sealed class ReadConfigurationQueryHandler : IQueryHandler<ReadConfigurationQuery, ConfigurationDto>
{
  private readonly PasswordSettings _passwordSettings;
  private readonly UniqueNameSettings _uniqueNameSettings;

  public ReadConfigurationQueryHandler(PasswordSettings passwordSettings, UniqueNameSettings uniqueNameSettings)
  {
    _passwordSettings = passwordSettings;
    _uniqueNameSettings = uniqueNameSettings;
  }

  public Task<ConfigurationDto> HandleAsync(ReadConfigurationQuery _, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();

    ConfigurationDto configuration = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto(_uniqueNameSettings),
      PasswordSettings = new PasswordSettingsDto(_passwordSettings)
    };
    return Task.FromResult(configuration);
  }
}
