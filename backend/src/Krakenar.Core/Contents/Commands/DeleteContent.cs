using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Contents.Commands;

public sealed record DeleteContentCommand(Guid Id, string? Language) : ICommand<ContentDto>;

internal sealed class DeleteContentCommandHandler : ICommandHandler<DeleteContentCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public DeleteContentCommandHandler(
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

  public async Task<ContentDto> HandleAsync(DeleteContentCommand command, CancellationToken cancellationToken)
  {
    new DeleteContentValidator().ValidateAndThrow(command);

    ContentId contentId = new(_applicationContext.RealmId, command.Id);
    Content content = await _contentRepository.LoadAsync(contentId, cancellationToken)
      ?? throw new EntityNotFoundException(contentId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, content, cancellationToken);

    if (string.IsNullOrWhiteSpace(command.Language))
    {
      ContentDto dto = await _contentQuerier.ReadAsync(content, cancellationToken);

      content.Delete(_applicationContext.Timestamp, _applicationContext.Party);
      await _contentRepository.SaveAsync(content, cancellationToken);

      return dto;
    }

    Language language = await _languageManager.FindAsync(command.Language, nameof(command.Language), cancellationToken);
    content.RemoveLocale(language, _applicationContext.Timestamp, _applicationContext.Party);
    await _contentRepository.SaveAsync(content, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
