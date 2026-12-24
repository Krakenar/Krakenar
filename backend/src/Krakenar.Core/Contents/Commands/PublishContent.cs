using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Contents.Commands;

public sealed record PublishContentCommand(Guid Id, string? Language) : ICommand<ContentDto>;

internal sealed class PublishContentCommandHandler : ICommandHandler<PublishContentCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentManager _contentManager;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public PublishContentCommandHandler(
    IApplicationContext applicationContext,
    IContentManager contentManager,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    ILanguageManager languageManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentManager = contentManager;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _languageManager = languageManager;
    _permissionService = permissionService;
  }

  public async Task<ContentDto> HandleAsync(PublishContentCommand command, CancellationToken cancellationToken)
  {
    ContentId contentId = new(_applicationContext.RealmId, command.Id);
    Content content = await _contentRepository.LoadAsync(contentId, cancellationToken)
      ?? throw new EntityNotFoundException(contentId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Publish, content, cancellationToken);

    if (string.IsNullOrWhiteSpace(command.Language))
    {
      content.Publish(_applicationContext.Timestamp, _applicationContext.Party);
    }
    else if (ContentHelper.IsInvariant(command.Language))
    {
      content.PublishInvariant(_applicationContext.Timestamp, _applicationContext.Party);
    }
    else
    {
      Language language = await _languageManager.FindAsync(command.Language, nameof(command.Language), cancellationToken);
      content.PublishLocale(language, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _contentManager.SaveAsync(content, contentType: null, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
