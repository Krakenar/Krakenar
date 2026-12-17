using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Commands;

public sealed record UpdateContentTypeCommand(Guid Id, UpdateContentTypePayload Payload) : ICommand<ContentTypeDto>;

internal sealed class UpdateContentTypeCommandHandler : ICommandHandler<UpdateContentTypeCommand, ContentTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeManager _contentTypeManager;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IPermissionService _permissionService;

  public UpdateContentTypeCommandHandler(
    IApplicationContext applicationContext,
    IContentTypeManager contentTypeManager,
    IContentTypeQuerier contentTypeQuerier,
    IContentTypeRepository contentTypeRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentTypeManager = contentTypeManager;
    _contentTypeQuerier = contentTypeQuerier;
    _contentTypeRepository = contentTypeRepository;
    _permissionService = permissionService;
  }

  public async Task<ContentTypeDto> HandleAsync(UpdateContentTypeCommand command, CancellationToken cancellationToken)
  {
    UpdateContentTypePayload payload = command.Payload;
    new UpdateContentTypeValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    ContentTypeId contentTypeId = new(_applicationContext.RealmId, command.Id);
    ContentType contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(contentTypeId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, contentType, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      contentType.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }
    contentType.Update(
      payload.IsInvariant,
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _contentTypeManager.SaveAsync(contentType, cancellationToken);

    return await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);
  }
}
