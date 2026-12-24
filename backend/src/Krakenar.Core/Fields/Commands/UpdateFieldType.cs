using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record UpdateFieldTypeCommand(Guid Id, UpdateFieldTypePayload Payload) : ICommand<FieldTypeDto>;

internal sealed class UpdateFieldTypeCommandHandler : ICommandHandler<UpdateFieldTypeCommand, FieldTypeDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IFieldManager _fieldManager;
  private readonly IFieldTypeQuerier _fieldTypeQuerier;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IPermissionService _permissionService;

  public UpdateFieldTypeCommandHandler(
    IApplicationContext applicationContext,
    IContentTypeQuerier contentTypeQuerier,
    IFieldManager fieldManager,
    IFieldTypeQuerier fieldTypeQuerier,
    IFieldTypeRepository fieldTypeRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentTypeQuerier = contentTypeQuerier;
    _fieldManager = fieldManager;
    _fieldTypeQuerier = fieldTypeQuerier;
    _fieldTypeRepository = fieldTypeRepository;
    _permissionService = permissionService;
  }

  public async Task<FieldTypeDto> HandleAsync(UpdateFieldTypeCommand command, CancellationToken cancellationToken)
  {
    UpdateFieldTypePayload payload = command.Payload;
    new UpdateFieldTypeValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    FieldTypeId fieldTypeId = new(_applicationContext.RealmId, command.Id);
    FieldType fieldType = await _fieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken)
      ?? throw new EntityNotFoundException(fieldTypeId, nameof(command.Id));
    new UpdateFieldTypeValidator(fieldType).ValidateAndThrow(payload);
    await _permissionService.CheckAsync(Actions.Update, fieldType, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      fieldType.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await SetSettingsAsync(fieldType, payload, cancellationToken);

    fieldType.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _fieldManager.SaveAsync(fieldType, cancellationToken);

    return await _fieldTypeQuerier.ReadAsync(fieldType, cancellationToken);
  }

  private async Task SetSettingsAsync(FieldType fieldType, UpdateFieldTypePayload payload, CancellationToken cancellationToken)
  {
    if (payload.Boolean is not null)
    {
      fieldType.SetSettings(BooleanSettings.Create(payload.Boolean), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.DateTime is not null)
    {
      fieldType.SetSettings(DateTimeSettings.Create(payload.DateTime), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.Number is not null)
    {
      fieldType.SetSettings(NumberSettings.Create(payload.Number), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.RelatedContent is not null)
    {
      if (!await _contentTypeQuerier.ExistsAsync(payload.RelatedContent.ContentTypeId, cancellationToken))
      {
        ContentTypeId contentTypeId = new(_applicationContext.RealmId, payload.RelatedContent.ContentTypeId);
        string propertyName = string.Join('.', nameof(payload.RelatedContent), nameof(payload.RelatedContent.ContentTypeId));
        throw new EntityNotFoundException(contentTypeId, propertyName);
      }
      fieldType.SetSettings(RelatedContentSettings.Create(payload.RelatedContent), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.RichText is not null)
    {
      fieldType.SetSettings(RichTextSettings.Create(payload.RichText), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.Select is not null)
    {
      fieldType.SetSettings(SelectSettings.Create(payload.Select.Options, payload.Select.IsMultiple), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.String is not null)
    {
      fieldType.SetSettings(StringSettings.Create(payload.String), _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.Tags is not null)
    {
      fieldType.SetSettings(TagsSettings.Create(payload.Tags), _applicationContext.Timestamp, _applicationContext.Party);
    }
  }
}
