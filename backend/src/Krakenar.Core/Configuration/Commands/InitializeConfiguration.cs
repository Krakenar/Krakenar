using FluentValidation;
using Krakenar.Core.Actors;
using Krakenar.Core.Caching;
using Krakenar.Core.Configuration.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Passwords;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Configuration.Commands;

public sealed record InitializeConfigurationCommand(string DefaultLocale, string UniqueName, string Password) : ICommand;

internal sealed class InitializeConfigurationCommandHandler : ICommandHandler<InitializeConfigurationCommand, Unit>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ICacheService _cacheService;
  private readonly IConfigurationQuerier _configurationQuerier;
  private readonly IConfigurationRepository _configurationRepository;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPasswordManager _passwordManager;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  public InitializeConfigurationCommandHandler(
    IApplicationContext applicationContext,
    ICacheService cacheService,
    IConfigurationQuerier configurationQuerier,
    IConfigurationRepository configurationRepository,
    ILanguageRepository languageRepository,
    IPasswordManager passwordManager,
    ITokenManager tokenManager,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _cacheService = cacheService;
    _configurationQuerier = configurationQuerier;
    _configurationRepository = configurationRepository;
    _languageRepository = languageRepository;
    _passwordManager = passwordManager;
    _tokenManager = tokenManager;
    _userRepository = userRepository;
  }

  public async Task<Unit> HandleAsync(InitializeConfigurationCommand command, CancellationToken cancellationToken)
  {
    ConfigurationAggregate? configuration = await _configurationRepository.LoadAsync(cancellationToken);
    if (configuration is null)
    {
      UniqueNameSettings uniqueNameSettings = new();
      PasswordSettings passwordSettings = new();
      new InitializeConfigurationValidator(uniqueNameSettings, passwordSettings).ValidateAndThrow(command);

      UserId userId = UserId.NewId(realmId: null);
      ActingParty party = new(new ActorId(userId), Subject: null);

      SigningKey signingKey = _tokenManager.GenerateSigningKey();
      configuration = ConfigurationAggregate.Initialize(signingKey, uniqueNameSettings, passwordSettings, _applicationContext.Timestamp, party);

      LanguageId languageId = LanguageId.NewId(realmId: null);
      Locale locale = new(command.DefaultLocale);
      Language defaultLanguage = new(languageId, locale, isDefault: true, _applicationContext.Timestamp, party);

      UniqueName uniqueName = new(uniqueNameSettings, command.UniqueName);
      Password password = _passwordManager.ValidateAndHash(command.Password, passwordSettings);
      User user = new(userId, uniqueName, password, _applicationContext.Timestamp, party);

      await _configurationRepository.SaveAsync(configuration, cancellationToken);
      await _languageRepository.SaveAsync(defaultLanguage, cancellationToken);
      await _userRepository.SaveAsync(user, cancellationToken);
    }
    _cacheService.Configuration = await _configurationQuerier.ReadAsync(configuration, cancellationToken);
    return Unit.Value;
  }
}
