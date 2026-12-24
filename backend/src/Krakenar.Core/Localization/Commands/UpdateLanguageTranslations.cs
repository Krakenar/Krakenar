using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Localization.Commands;

public sealed record UpdateLanguageTranslationsCommand(Guid Id, UpdateLanguageTranslationsPayload Payload) : ICommand<LanguageDto>;

internal sealed class UpdateLanguageTranslationsCommandHandler : ICommandHandler<UpdateLanguageTranslationsCommand, LanguageDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPermissionService _permissionService;

  public UpdateLanguageTranslationsCommandHandler(
    IApplicationContext applicationContext,
    ILanguageQuerier languageQuerier,
    ILanguageRepository languageRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _languageQuerier = languageQuerier;
    _languageRepository = languageRepository;
    _permissionService = permissionService;
  }

  public async Task<LanguageDto> HandleAsync(UpdateLanguageTranslationsCommand command, CancellationToken cancellationToken)
  {
    UpdateLanguageTranslationsPayload payload = command.Payload;
    new UpdateLanguageTranslationsValidator().ValidateAndThrow(payload);

    LanguageId languageId = new(_applicationContext.RealmId, command.Id);
    Language language = await _languageRepository.LoadAsync(languageId, cancellationToken)
      ?? throw new EntityNotFoundException(languageId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, language, cancellationToken);

    Dictionary<Identifier, TranslationValue?> translations = new(capacity: payload.Translations.Count);
    foreach (KeyValuePair<string, string?> translation in payload.Translations)
    {
      Identifier key = new(translation.Key);
      TranslationValue? value = TranslationValue.TryCreate(translation.Value);
      translations[key] = value;
    }
    language.UpdateTranslations(translations.AsReadOnly(), _applicationContext.Timestamp, _applicationContext.Party);

    await _languageRepository.SaveAsync(language, cancellationToken);

    return await _languageQuerier.ReadAsync(language, cancellationToken);
  }
}
