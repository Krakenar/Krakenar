using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Commands;

public sealed record CreateOrReplaceContentTypeCommand(CreateOrReplaceContentTypePayload Payload, Guid? Id) : ICommand<CreateOrReplaceContentTypeResult>;

internal sealed class CreateOrReplaceContentTypeCommandHandler : ICommandHandler<CreateOrReplaceContentTypeCommand, CreateOrReplaceContentTypeResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeManager _contentTypeManager;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceContentTypeCommandHandler(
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

  public async Task<CreateOrReplaceContentTypeResult> HandleAsync(CreateOrReplaceContentTypeCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentTypePayload payload = command.Payload;
    new CreateOrReplaceContentTypeValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    ContentTypeId contentTypeId = ContentTypeId.NewId(_applicationContext.RealmId);
    ContentType? contentType = null;
    if (command.Id.HasValue)
    {
      contentTypeId = new(_applicationContext.RealmId, command.Id.Value);
      contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken);
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (contentType is null)
    {
      await _permissionService.CheckAsync(Actions.CreateContentType, cancellationToken);

      contentType = new ContentType(contentTypeId, uniqueName, payload.IsInvariant, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, contentType, cancellationToken);

      contentType.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }

    contentType.Update(
      created ? null : payload.IsInvariant,
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _contentTypeManager.SaveAsync(contentType, cancellationToken);

    ContentTypeDto dto = await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);
    return new CreateOrReplaceContentTypeResult(dto, created);
  }
}
