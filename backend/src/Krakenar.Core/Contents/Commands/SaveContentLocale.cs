using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Contents.Commands;

public sealed record SaveContentLocaleCommand(Guid Id, string Language, SaveContentLocalePayload Payload) : ICommand<ContentDto>;

internal sealed class SaveContentLocaleCommandHandler : ICommandHandler<SaveContentLocaleCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentManager _contentManager;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public SaveContentLocaleCommandHandler(
    IApplicationContext applicationContext,
    IContentManager contentManager,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    IContentTypeRepository contentTypeRepository,
    ILanguageManager languageManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentManager = contentManager;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _contentTypeRepository = contentTypeRepository;
    _languageManager = languageManager;
    _permissionService = permissionService;
  }

  public async Task<ContentDto> HandleAsync(SaveContentLocaleCommand command, CancellationToken cancellationToken)
  {
    SaveContentLocalePayload payload = command.Payload;
    new SaveContentLocaleValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    ContentId contentId = new(_applicationContext.RealmId, command.Id);
    Content content = await _contentRepository.LoadAsync(contentId, cancellationToken)
      ?? throw new EntityNotFoundException(contentId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, content, cancellationToken);

    ContentType contentType = await _contentTypeRepository.LoadAsync(content.ContentTypeId, cancellationToken)
      ?? throw new InvalidOperationException($"The content type 'Id={content.ContentTypeId}' was not loaded.");
    if (contentType.IsInvariant)
    {
      throw new IncompatibleContentLocaleException(contentType, command.Language, nameof(command.Language));
    }

    Language language = await _languageManager.FindAsync(command.Language, nameof(command.Language), cancellationToken);

    ContentLocale locale = new(
      new UniqueName(_applicationContext.UniqueNameSettings, payload.UniqueName),
      DisplayName.TryCreate(payload.DisplayName),
      Description.TryCreate(payload.Description),
      FieldHelper.ToDictionary(payload.FieldValues, contentType));

    content.SetLocale(language, locale, _applicationContext.Timestamp, _applicationContext.Party);

    await _contentManager.SaveAsync(content, contentType, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
