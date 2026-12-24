using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Contents.Commands;

public sealed record UnpublishContentCommand(Guid Id, string? Language) : ICommand<ContentDto>;

internal sealed class UnpublishContentCommandHandler : ICommandHandler<UnpublishContentCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public UnpublishContentCommandHandler(
    IApplicationContext applicationContext,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    ILanguageManager languageManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _languageManager = languageManager;
    _permissionService = permissionService;
  }

  public async Task<ContentDto> HandleAsync(UnpublishContentCommand command, CancellationToken cancellationToken)
  {
    ContentId contentId = new(_applicationContext.RealmId, command.Id);
    Content content = await _contentRepository.LoadAsync(contentId, cancellationToken)
      ?? throw new EntityNotFoundException(contentId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Unpublish, content, cancellationToken);

    if (string.IsNullOrWhiteSpace(command.Language))
    {
      content.Unpublish(_applicationContext.Timestamp, _applicationContext.Party);
    }
    else if (ContentHelper.IsInvariant(command.Language))
    {
      content.UnpublishInvariant(_applicationContext.Timestamp, _applicationContext.Party);
    }
    else
    {
      Language language = await _languageManager.FindAsync(command.Language, nameof(command.Language), cancellationToken);
      content.UnpublishLocale(language, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _contentRepository.SaveAsync(content, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
