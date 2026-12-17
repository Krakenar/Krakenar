using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Fields.Commands;

public sealed record CreateOrReplaceFieldTypeCommand(CreateOrReplaceFieldTypePayload Payload, Guid? Id) : ICommand<CreateOrReplaceFieldTypeResult>;

internal sealed class CreateOrReplaceFieldTypeCommandHandler : ICommandHandler<CreateOrReplaceFieldTypeCommand, CreateOrReplaceFieldTypeResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IFieldManager _fieldManager;
  private readonly IFieldTypeQuerier _fieldTypeQuerier;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceFieldTypeCommandHandler(
    IApplicationContext applicationContext,
    IFieldManager fieldManager,
    IFieldTypeQuerier fieldTypeQuerier,
    IFieldTypeRepository fieldTypeRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _fieldManager = fieldManager;
    _fieldTypeQuerier = fieldTypeQuerier;
    _fieldTypeRepository = fieldTypeRepository;
    _permissionService = permissionService;
  }

  public async Task<CreateOrReplaceFieldTypeResult> HandleAsync(CreateOrReplaceFieldTypeCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceFieldTypePayload payload = command.Payload;

    FieldTypeId fieldTypeId = FieldTypeId.NewId(_applicationContext.RealmId);
    FieldType? fieldType = null;
    if (command.Id.HasValue)
    {
      fieldTypeId = new(_applicationContext.RealmId, command.Id.Value);
      fieldType = await _fieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken);
    }

    new CreateOrReplaceFieldTypeValidator(_applicationContext.UniqueNameSettings, fieldType?.DataType).ValidateAndThrow(payload);

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
    FieldTypeSettings settings = null!; // TODO(fpion): _fieldManager.CreateSettings(payload);

    bool created = false;
    if (fieldType is null)
    {
      await _permissionService.CheckAsync(Actions.CreateFieldType, cancellationToken);

      fieldType = new FieldType(fieldTypeId, uniqueName, settings, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, fieldType, cancellationToken);

      fieldType.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
      fieldType.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }

    fieldType.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _fieldManager.SaveAsync(fieldType, cancellationToken);

    FieldTypeDto dto = await _fieldTypeQuerier.ReadAsync(fieldType, cancellationToken);
    return new CreateOrReplaceFieldTypeResult(dto, created);
  }
}
