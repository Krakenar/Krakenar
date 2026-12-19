using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Commands;

public sealed record CreateContentCommand(CreateContentPayload Payload) : ICommand<ContentDto>;

internal sealed class CreateContentCommandHandler : ICommandHandler<CreateContentCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentManager _contentManager;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeManager _contentTypeManager;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public CreateContentCommandHandler(
    IApplicationContext applicationContext,
    IContentManager contentManager,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    IContentTypeManager contentTypeManager,
    ILanguageManager languageManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentManager = contentManager;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _contentTypeManager = contentTypeManager;
    _languageManager = languageManager;
    _permissionService = permissionService;
  }

  public async Task<ContentDto> HandleAsync(CreateContentCommand command, CancellationToken cancellationToken)
  {
    CreateContentPayload payload = command.Payload;
    new CreateContentValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    await _permissionService.CheckAsync(Actions.CreateContent, cancellationToken);

    ContentType contentType = await _contentTypeManager.FindAsync(payload.ContentType, nameof(payload.ContentType), cancellationToken);

    #region TODO(fpion): refactor
    Language? language = null;
    string? errorMessage = null;
    if (string.IsNullOrWhiteSpace(payload.Language))
    {
      if (!contentType.IsInvariant)
      {
        errorMessage = $"'{nameof(payload.Language)}' cannot be null. The content type is not invariant.";
      }
    }
    else if (contentType.IsInvariant)
    {
      errorMessage = $"'{nameof(payload.Language)}' must be null. The content type is invariant.";
    }
    else
    {
      language = await _languageManager.FindAsync(payload.Language, nameof(payload.Language), cancellationToken);
    }
    if (errorMessage is not null)
    {
      ValidationFailure failure = new(nameof(payload.Language), errorMessage, payload.Language)
      {
        ErrorCode = "InvariantValidator"
      };
      throw new ValidationException([failure]);
    }
    #endregion

    ContentId contentId = ContentId.NewId(_applicationContext.RealmId);
    if (payload.Id.HasValue)
    {
      contentId = new(_applicationContext.RealmId, payload.Id.Value);
      Content? existing = await _contentRepository.LoadAsync(contentId, cancellationToken);
      if (existing is not null)
      {
        throw new ContentIdAlreadyUsedException(contentId, nameof(payload.Id));
      }
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
    DisplayName? displayName = DisplayName.TryCreate(payload.DisplayName);
    Description? description = Description.TryCreate(payload.Description);
    ContentLocale locale = new(uniqueName, displayName, description);

    Content content = new(contentId, contentType, locale, _applicationContext.Timestamp, _applicationContext.Party);
    if (language is not null)
    {
      content.SetLocale(language, locale, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _contentManager.SaveAsync(content, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
