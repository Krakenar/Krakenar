using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record SwapFieldDefinitionsCommand(
  Guid ContentTypeId,
  SwapFieldDefinitionsPayload Payload) : ICommand<ContentTypeDto>;

internal sealed class SwapFieldDefinitionsCommandHandler : ICommandHandler<SwapFieldDefinitionsCommand, ContentTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IPermissionService _permissionService;

  public SwapFieldDefinitionsCommandHandler(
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

  public async Task<ContentTypeDto> HandleAsync(SwapFieldDefinitionsCommand command, CancellationToken cancellationToken)
  {
    SwapFieldDefinitionsPayload payload = command.Payload;
    new SwapFieldDefinitionsValidator().ValidateAndThrow(payload);

    ContentTypeId contentTypeId = new(_applicationContext.RealmId, command.ContentTypeId);
    ContentType contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(contentTypeId, nameof(command.ContentTypeId));
    await _permissionService.CheckAsync(Actions.Update, contentType, cancellationToken);

    contentType.SwapFields(payload.First, payload.Second, _applicationContext.Timestamp, _applicationContext.Party);

    await _contentTypeRepository.SaveAsync(contentType, cancellationToken);

    return await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);
  }
}
