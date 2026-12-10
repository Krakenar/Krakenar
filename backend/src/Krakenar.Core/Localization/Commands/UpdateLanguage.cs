using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Localization.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Localization.Commands;

public sealed record UpdateLanguageCommand(Guid Id, UpdateLanguagePayload Payload) : ICommand<LanguageDto>;

internal sealed class UpdateLanguageCommandHandler : ICommandHandler<UpdateLanguageCommand, LanguageDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageManager _languageManager;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPermissionService _permissionService;

  public UpdateLanguageCommandHandler(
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

  public async Task<LanguageDto> HandleAsync(UpdateLanguageCommand command, CancellationToken cancellationToken)
  {
    UpdateLanguagePayload payload = command.Payload;
    new UpdateLanguageValidator().ValidateAndThrow(payload);

    LanguageId languageId = new(_applicationContext.RealmId, command.Id);
    Language language = await _languageRepository.LoadAsync(languageId, cancellationToken)
      ?? throw new EntityNotFoundException(languageId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, language, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.Locale))
    {
      language.SetLocale(new Locale(payload.Locale), _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _languageManager.SaveAsync(language, cancellationToken);

    return await _languageQuerier.ReadAsync(language, cancellationToken);
  }
}
