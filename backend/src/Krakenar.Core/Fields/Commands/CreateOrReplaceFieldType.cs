using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Fields.Commands;

public sealed record CreateOrReplaceFieldTypeCommand(CreateOrReplaceFieldTypePayload Payload, Guid? Id) : ICommand<CreateOrReplaceFieldTypeResult>;

internal sealed class CreateOrReplaceFieldTypeCommandHandler : ICommandHandler<CreateOrReplaceFieldTypeCommand, CreateOrReplaceFieldTypeResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentTypeQuerier _contentTypeQuerier;
  private readonly IFieldManager _fieldManager;
  private readonly IFieldTypeQuerier _fieldTypeQuerier;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceFieldTypeCommandHandler(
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

  public async Task<CreateOrReplaceFieldTypeResult> HandleAsync(CreateOrReplaceFieldTypeCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceFieldTypePayload payload = command.Payload;
    new CreateOrReplaceFieldTypeValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    FieldTypeId fieldTypeId = FieldTypeId.NewId(_applicationContext.RealmId);
    FieldType? fieldType = null;
    if (command.Id.HasValue)
    {
      fieldTypeId = new(_applicationContext.RealmId, command.Id.Value);
      fieldType = await _fieldTypeRepository.LoadAsync(fieldTypeId, cancellationToken);
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
    FieldTypeSettings settings = await GetSettingsAsync(payload, cancellationToken);

    bool created = false;
    if (fieldType is null)
    {
      await _permissionService.CheckAsync(Actions.CreateFieldType, cancellationToken);

      fieldType = new FieldType(fieldTypeId, uniqueName, settings, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      new CreateOrReplaceFieldTypeValidator(fieldType).ValidateAndThrow(payload);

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

  private async Task<FieldTypeSettings> GetSettingsAsync(CreateOrReplaceFieldTypePayload payload, CancellationToken cancellationToken)
  {
    List<FieldTypeSettings> settings = new(capacity: 8);
    if (payload.Boolean is not null)
    {
      settings.Add(BooleanSettings.Create(payload.Boolean));
    }
    if (payload.DateTime is not null)
    {
      settings.Add(DateTimeSettings.Create(payload.DateTime));
    }
    if (payload.Number is not null)
    {
      settings.Add(NumberSettings.Create(payload.Number));
    }
    if (payload.RelatedContent is not null)
    {
      if (!await _contentTypeQuerier.ExistsAsync(payload.RelatedContent.ContentTypeId, cancellationToken))
      {
        ContentTypeId contentTypeId = new(_applicationContext.RealmId, payload.RelatedContent.ContentTypeId);
        string propertyName = string.Join('.', nameof(payload.RelatedContent), nameof(payload.RelatedContent.ContentTypeId));
        throw new EntityNotFoundException(contentTypeId, propertyName);
      }
      settings.Add(RelatedContentSettings.Create(payload.RelatedContent));
    }
    if (payload.RichText is not null)
    {
      settings.Add(RichTextSettings.Create(payload.RichText));
    }
    if (payload.Select is not null)
    {
      settings.Add(SelectSettings.Create(payload.Select.Options, payload.Select.IsMultiple));
    }
    if (payload.String is not null)
    {
      settings.Add(StringSettings.Create(payload.String));
    }
    if (payload.Tags is not null)
    {
      settings.Add(TagsSettings.Create(payload.Tags));
    }
    return settings.Single();
  }
}
