using FluentValidation;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization;
using Krakenar.Core.Passwords;
using Krakenar.Core.Platform.Validators;
using Krakenar.Core.Users;

namespace Krakenar.Core.Platform.Commands;

public sealed record InitializePlatformCommand(string DefaultLocale, string? Username, string? Password) : ICommand;

internal sealed class InitializePlatformCommandHandler : ICommandHandler<InitializePlatformCommand, Unit>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageManager _languageManager;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly IPasswordManager _passwordManager;
  private readonly IUserManager _userManager;
  private readonly IUserQuerier _userQuerier;

  public InitializePlatformCommandHandler(
    IApplicationContext applicationContext,
    ILanguageManager languageManager,
    ILanguageQuerier languageQuerier,
    IPasswordManager passwordManager,
    IUserManager userManager,
    IUserQuerier userQuerier)
  {
    _applicationContext = applicationContext;
    _languageManager = languageManager;
    _languageQuerier = languageQuerier;
    _passwordManager = passwordManager;
    _userManager = userManager;
    _userQuerier = userQuerier;
  }

  public async Task<Unit> HandleAsync(InitializePlatformCommand command, CancellationToken cancellationToken)
  {
    new InitializePlatformValidator(_applicationContext.UniqueNameSettings, _applicationContext.PasswordSettings).ValidateAndThrow(command);

    if (!await _languageQuerier.DefaultExistsAsync(cancellationToken))
    {
      LanguageId languageId = LanguageId.NewId(realmId: null);
      Locale locale = new(command.DefaultLocale);
      Language language = new(languageId, locale, isDefault: true, _applicationContext.Timestamp, _applicationContext.Party);

      await _languageManager.SaveAsync(language, cancellationToken);
    }

    if (!string.IsNullOrWhiteSpace(command.Username) && !string.IsNullOrWhiteSpace(command.Password) && !await _userQuerier.AnyAsync(cancellationToken))
    {
      UserId userId = UserId.NewId(realmId: null);
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, command.Username);
      Password password = _passwordManager.ValidateAndHash(command.Password);
      User user = new(userId, uniqueName, password, _applicationContext.Timestamp, _applicationContext.Party);

      await _userManager.SaveAsync(user, cancellationToken);
    }

    return Unit.Value;
  }
}
