using Krakenar.Contracts.Localization;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Localization.Commands;

public sealed record DeleteLanguageCommand(Guid Id) : ICommand<LanguageDto>;

internal sealed class DeleteLanguageCommandHandler : ICommandHandler<DeleteLanguageCommand, LanguageDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ILanguageQuerier _languageQuerier;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPermissionService _permissionService;

  public DeleteLanguageCommandHandler(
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

  public async Task<LanguageDto> HandleAsync(DeleteLanguageCommand command, CancellationToken cancellationToken)
  {
    LanguageId languageId = new(_applicationContext.RealmId, command.Id);
    Language language = await _languageRepository.LoadAsync(languageId, cancellationToken)
      ?? throw new EntityNotFoundException(languageId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, language, cancellationToken);

    if (language.IsDefault)
    {
      throw new CannotDeleteDefaultLanguageException(language);
    }

    LanguageDto dto = await _languageQuerier.ReadAsync(language, cancellationToken);

    language.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _languageRepository.SaveAsync(language, cancellationToken);

    return dto;
  }
}
