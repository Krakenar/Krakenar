using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Commands;

public sealed record CreateOrReplaceContentCommand(CreateOrReplaceContentPayload Payload, Guid? Id) : ICommand<CreateOrReplaceContentResult>;

internal sealed class CreateOrReplaceContentCommandHandler : ICommandHandler<CreateOrReplaceContentCommand, CreateOrReplaceContentResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentManager _contentManager;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeManager _contentTypeManager;
  private readonly IPermissionService _permissionService;

  public CreateOrReplaceContentCommandHandler(
    IApplicationContext applicationContext,
    IContentManager contentManager,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    IContentTypeManager contentTypeManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentManager = contentManager;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _contentTypeManager = contentTypeManager;
    _permissionService = permissionService;
  }

  public async Task<CreateOrReplaceContentResult> HandleAsync(CreateOrReplaceContentCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentPayload payload = command.Payload;
    new CreateOrReplaceContentValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    ContentId contentId = ContentId.NewId(_applicationContext.RealmId);
    Content? content = null;
    if (command.Id.HasValue)
    {
      contentId = new ContentId(_applicationContext.RealmId, command.Id.Value);
      content = await _contentRepository.LoadAsync(contentId, cancellationToken);
    }

    ContentType contentType = await _contentTypeManager.FindAsync(payload.ContentType, nameof(payload.ContentType), cancellationToken);

    ContentLocale invariant = new(
      new UniqueName(_applicationContext.UniqueNameSettings, payload.UniqueName),
      DisplayName.TryCreate(payload.DisplayName),
      Description.TryCreate(payload.Description),
      GetFieldValues(payload, contentType));

    bool created = false;
    if (content is null)
    {
      await _permissionService.CheckAsync(Actions.CreateContent, cancellationToken);

      content = new Content(contentId, contentType, invariant, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, content, cancellationToken);

      if (!content.ContentTypeId.Equals(contentType.Id))
      {
        throw new ContentTypeCannotBeChangedException(content, contentType);
      }

      content.SetInvariant(invariant, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _contentManager.SaveAsync(content, contentType, cancellationToken);

    ContentDto dto = await _contentQuerier.ReadAsync(content, cancellationToken);
    return new CreateOrReplaceContentResult(dto, created);
  }

  private static Dictionary<Guid, FieldValue> GetFieldValues(CreateOrReplaceContentPayload payload, ContentType contentType)
  {
    int capacity = payload.FieldValues.Count;
    Dictionary<Guid, FieldValue> fieldValues = new(capacity);
    List<ValidationFailure> failures = new(capacity);

    foreach (KeyValuePair<string, string> fieldValue in payload.FieldValues)
    {
      FieldDefinition? field = contentType.ResolveField(fieldValue.Key);
      FieldValue value = new(fieldValue.Value);
      if (field is null)
      {
        failures.Add(new UndefinedFieldFailure(contentType, fieldValue.Key, value));
      }
      else
      {
        fieldValues[field.Id] = value;
      }
    }

    if (failures.Count > 0)
    {
      throw new ValidationException(failures);
    }

    return fieldValues;
  }
}
