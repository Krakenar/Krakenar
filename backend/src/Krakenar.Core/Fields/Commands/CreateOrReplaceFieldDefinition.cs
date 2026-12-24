using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record CreateOrReplaceFieldDefinitionCommand(
  Guid ContentTypeId,
  CreateOrReplaceFieldDefinitionPayload Payload,
  Guid? FieldId) : ICommand<ContentTypeDto>;

internal sealed class CreateOrReplaceFieldDefinitionCommandHandler : ICommandHandler<CreateOrReplaceFieldDefinitionCommand, ContentTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IFieldManager _fieldManager;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceFieldDefinitionCommandHandler(
    IApplicationContext applicationContext,
    IContentTypeQuerier contentTypeQuerier,
    IContentTypeRepository contentTypeRepository,
    IFieldManager fieldManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentTypeQuerier = contentTypeQuerier;
    _contentTypeRepository = contentTypeRepository;
    _fieldManager = fieldManager;
    _permissionService = permissionService;
  }

  public async Task<ContentTypeDto> HandleAsync(CreateOrReplaceFieldDefinitionCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceFieldDefinitionPayload payload = command.Payload;
    new CreateOrReplaceFieldDefinitionValidator().ValidateAndThrow(payload);

    ContentTypeId contentTypeId = new(_applicationContext.RealmId, command.ContentTypeId);
    ContentType contentType = await _contentTypeRepository.LoadAsync(contentTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(contentTypeId, nameof(command.ContentTypeId));
    await _permissionService.CheckAsync(Actions.Update, contentType, cancellationToken);

    FieldType fieldType = await _fieldManager.FindAsync(payload.FieldType, nameof(payload.FieldType), cancellationToken);
    FieldDefinition fieldDefinition = new(
      command.FieldId ?? Guid.NewGuid(),
      fieldType.Id,
      payload.IsInvariant,
      payload.IsRequired,
      payload.IsIndexed,
      payload.IsUnique,
      new Identifier(payload.UniqueName),
      DisplayName.TryCreate(payload.DisplayName),
      Description.TryCreate(payload.Description),
      Placeholder.TryCreate(payload.Placeholder));
    contentType.SetField(fieldDefinition, _applicationContext.Timestamp, _applicationContext.Party);

    await _contentTypeRepository.SaveAsync(contentType, cancellationToken);

    return await _contentTypeQuerier.ReadAsync(contentType, cancellationToken);
  }
}
