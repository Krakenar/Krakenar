using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record UpdateFieldDefinitionCommand(
  Guid ContentTypeId,
  Guid FieldId,
  UpdateFieldDefinitionPayload Payload) : ICommand<ContentTypeDto>;

internal sealed class UpdateFieldDefinitionCommandHandler : ICommandHandler<UpdateFieldDefinitionCommand, ContentTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IPermissionService _permissionService;

  public UpdateFieldDefinitionCommandHandler(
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

  public async Task<ContentTypeDto> HandleAsync(UpdateFieldDefinitionCommand command, CancellationToken cancellationToken)
  {
    UpdateFieldDefinitionPayload payload = command.Payload;
    new UpdateFieldDefinitionValidator().ValidateAndThrow(payload);

    ContentTypeId contentTypeId = new(_applicationContext.RealmId, command.ContentTypeId);
    ContentType contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(contentTypeId, nameof(command.ContentTypeId));
    await _permissionService.CheckAsync(Actions.Update, contentType, cancellationToken);

    FieldDefinition existingField = contentType.TryGetField(command.FieldId)
      ?? throw new EntityNotFoundException(_applicationContext.RealmId, nameof(FieldDefinition), command.FieldId.ToString(), nameof(command.FieldId));

    FieldDefinition fieldDefinition = new(
      existingField.Id,
      existingField.FieldTypeId,
      payload.IsInvariant ?? existingField.IsInvariant,
      payload.IsRequired ?? existingField.IsRequired,
      payload.IsIndexed ?? existingField.IsIndexed,
      payload.IsUnique ?? existingField.IsUnique,
      Identifier.TryCreate(payload.UniqueName) ?? existingField.UniqueName,
      payload.DisplayName is null ? existingField.DisplayName : DisplayName.TryCreate(payload.DisplayName.Value),
      payload.Description is null ? existingField.Description : Description.TryCreate(payload.Description.Value),
      payload.Placeholder is null ? existingField.Placeholder : Placeholder.TryCreate(payload.Placeholder.Value));
    contentType.SetField(fieldDefinition, _applicationContext.Timestamp, _applicationContext.Party);

    await _contentTypeRepository.SaveAsync(contentType, cancellationToken);

    return await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);
  }
}
