using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Templates.Validators;

namespace Krakenar.Core.Templates.Commands;

public sealed record CreateOrReplaceTemplateCommand(CreateOrReplaceTemplatePayload Payload, Guid? Id) : ICommand<CreateOrReplaceTemplateResult>;

internal sealed class CreateOrReplaceTemplateCommandHandler : ICommandHandler<CreateOrReplaceTemplateCommand, CreateOrReplaceTemplateResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ITemplateManager _templateManager;
  private readonly ITemplateQuerier _templateQuerier;
  private readonly ITemplateRepository _templateRepository;

  public CreateOrReplaceTemplateCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ITemplateManager templateManager,
    ITemplateQuerier templateQuerier,
    ITemplateRepository templateRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _templateManager = templateManager;
    _templateQuerier = templateQuerier;
    _templateRepository = templateRepository;
  }

  public async Task<CreateOrReplaceTemplateResult> HandleAsync(CreateOrReplaceTemplateCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceTemplatePayload payload = command.Payload;
    new CreateOrReplaceTemplateValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    TemplateId templateId = TemplateId.NewId(_applicationContext.RealmId);
    Template? template = null;
    if (command.Id.HasValue)
    {
      templateId = new(_applicationContext.RealmId, command.Id.Value);
      template = await _templateRepository.LoadAsync(templateId, cancellationToken);
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
    TemplateContent content = TemplateContent.Create(payload.Content);

    bool created = false;
    if (template is null)
    {
      await _permissionService.CheckAsync(Actions.CreateTemplate, cancellationToken);

      template = new Template(templateId, uniqueName, content, _applicationContext.Timestamp, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, template, cancellationToken);

      template.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }

    template.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      new Optional<TemplateSubject>(TemplateSubject.TryCreate(payload.Subject)),
      content,
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _templateManager.SaveAsync(template, cancellationToken);

    TemplateDto dto = await _templateQuerier.ReadAsync(template, cancellationToken);
    return new CreateOrReplaceTemplateResult(dto, created);
  }
}
