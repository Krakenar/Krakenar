using Krakenar.Contracts.Localization;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Localization.Commands;

public sealed record SetDefaultLanguageCommand(Guid Id) : ICommand<LanguageDto>;

internal sealed class SetDefaultLanguageCommandHandler : ICommandHandler<SetDefaultLanguageCommand, LanguageDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPermissionService _permissionService;

  public SetDefaultLanguageCommandHandler(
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

  public async Task<LanguageDto> HandleAsync(SetDefaultLanguageCommand command, CancellationToken cancellationToken)
  {
    LanguageId languageId = new(_applicationContext.RealmId, command.Id);
    Language language = await _languageRepository.LoadAsync(languageId, cancellationToken)
      ?? throw new EntityNotFoundException(languageId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SetDefault, language, cancellationToken);

    if (!language.IsDefault)
    {
      Language defaultLanguage = await _languageRepository.LoadDefaultAsync(cancellationToken);
      defaultLanguage.SetDefault(false, _applicationContext.Timestamp, _applicationContext.Party);
      language.SetDefault(true, _applicationContext.Timestamp, _applicationContext.Party);

      await _languageRepository.SaveAsync([defaultLanguage, language], cancellationToken);
    }

    return await _languageQuerier.ReadAsync(language, cancellationToken);
  }
}
