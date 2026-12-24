using Krakenar.Contracts.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Contents.Commands;

public sealed record DeleteContentTypeCommand(Guid Id) : ICommand<ContentTypeDto>;

internal sealed class DeleteContentTypeCommandHandler : ICommandHandler<DeleteContentTypeCommand, ContentTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IPermissionService _permissionService;

  public DeleteContentTypeCommandHandler(
    IApplicationContext applicationContext,
    IContentTypeQuerier contentTypeQuerier,
    IContentTypeRepository contentTypeRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentTypeQuerier = contentTypeQuerier;
    _contentTypeRepository = contentTypeRepository;
    _permissionService = permissionService;
  }

  public async Task<ContentTypeDto> HandleAsync(DeleteContentTypeCommand command, CancellationToken cancellationToken)
  {
    ContentTypeId contentTypeId = new(_applicationContext.RealmId, command.Id);
    ContentType contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(contentTypeId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, contentType, cancellationToken);

    ContentTypeDto dto = await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);

    contentType.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _contentTypeRepository.SaveAsync(contentType, cancellationToken);

    return dto;
  }
}
