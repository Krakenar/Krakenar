using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Fields.Commands;

public sealed record UpdateFieldTypeCommand(Guid Id, UpdateFieldTypePayload Payload) : ICommand<FieldTypeDto>;

internal sealed class UpdateFieldTypeCommandHandler : ICommandHandler<UpdateFieldTypeCommand, FieldTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IFieldManager _fieldManager;
  private readonly IFieldTypeQuerier _fieldTypeQuerier;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IPermissionService _permissionService;

  public UpdateFieldTypeCommandHandler(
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

  public async Task<FieldTypeDto> HandleAsync(UpdateFieldTypeCommand command, CancellationToken cancellationToken)
  {
    UpdateFieldTypePayload payload = command.Payload;

    FieldTypeId fieldTypeId = new(_applicationContext.RealmId, command.Id);
    FieldType fieldType = await _fieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(fieldTypeId, nameof(command.Id));

    new UpdateFieldTypeValidator(_applicationContext.UniqueNameSettings, fieldType.DataType).ValidateAndThrow(payload);
    await _permissionService.CheckAsync(Actions.Update, fieldType, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      fieldType.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }

    FieldTypeSettings? settings = null!; // TODO(fpion): _fieldManager.CreateSettings(payload);
    if (settings is not null)
    {
      fieldType.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }

    fieldType.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _fieldManager.SaveAsync(fieldType, cancellationToken);

    return await _fieldTypeQuerier.ReadAsync(fieldType, cancellationToken);
  }
}
