using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Localization.Commands;

public sealed record CreateOrReplaceLanguageCommand(CreateOrReplaceLanguagePayload Payload, Guid? Id) : ICommand<CreateOrReplaceLanguageResult>;

internal sealed class CreateOrReplaceLanguageCommandHandler : ICommandHandler<CreateOrReplaceLanguageCommand, CreateOrReplaceLanguageResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageManager _languageManager;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceLanguageCommandHandler(
    IApplicationContext applicationContext,
    ILanguageManager languageManager,
    ILanguageQuerier languageQuerier,
    ILanguageRepository languageRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _languageManager = languageManager;
    _languageQuerier = languageQuerier;
    _languageRepository = languageRepository;
    _permissionService = permissionService;
  }

  public async Task<CreateOrReplaceLanguageResult> HandleAsync(CreateOrReplaceLanguageCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceLanguagePayload payload = command.Payload;
    new CreateOrReplaceLanguageValidator().ValidateAndThrow(payload);

    LanguageId languageId = LanguageId.NewId(_applicationContext.RealmId);
    Language? language = null;
    if (command.Id.HasValue)
    {
      languageId = new LanguageId(_applicationContext.RealmId, command.Id.Value);
      language = await _languageRepository.LoadAsync(languageId, cancellationToken);
    }

    Locale locale = new(payload.Locale);

    bool created = false;
    if (language is null)
    {
      await _permissionService.CheckAsync(Actions.CreateLanguage, cancellationToken);

      language = new Language(languageId, locale, isDefault: false, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, language, cancellationToken);

      language.SetLocale(locale, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _languageManager.SaveAsync(language, cancellationToken);

    LanguageDto dto = await _languageQuerier.ReadAsync(language, cancellationToken);
    return new CreateOrReplaceLanguageResult(dto, created);
  }
}
