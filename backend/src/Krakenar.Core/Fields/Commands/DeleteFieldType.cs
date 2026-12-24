using Krakenar.Contracts.Fields;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record DeleteFieldTypeCommand(Guid Id) : ICommand<FieldTypeDto>;

internal sealed class DeleteFieldTypeCommandHandler : ICommandHandler<DeleteFieldTypeCommand, FieldTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IFieldTypeQuerier _fieldTypeQuerier;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IPermissionService _permissionService;

  public DeleteFieldTypeCommandHandler(
    IApplicationContext applicationContext,
    IFieldTypeQuerier fieldTypeQuerier,
    IFieldTypeRepository fieldTypeRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _fieldTypeQuerier = fieldTypeQuerier;
    _fieldTypeRepository = fieldTypeRepository;
    _permissionService = permissionService;
  }

  public async Task<FieldTypeDto> HandleAsync(DeleteFieldTypeCommand command, CancellationToken cancellationToken)
  {
    FieldTypeId fieldTypeId = new(_applicationContext.RealmId, command.Id);
    FieldType fieldType = await _fieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(fieldTypeId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, fieldType, cancellationToken);

    FieldTypeDto dto = await _fieldTypeQuerier.ReadAsync(fieldType, cancellationToken);

    fieldType.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _fieldTypeRepository.SaveAsync(fieldType, cancellationToken);

    return dto;
  }
}
