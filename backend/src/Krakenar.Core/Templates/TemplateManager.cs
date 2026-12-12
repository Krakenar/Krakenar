using Krakenar.Core.Templates.Events;

namespace Krakenar.Core.Templates;

public interface ITemplateManager
{
  Task<Template> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(Template template, CancellationToken cancellationToken = default);
}

public class TemplateManager : ITemplateManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual ITemplateQuerier TemplateQuerier { get; }
  protected virtual ITemplateRepository TemplateRepository { get; }

  public TemplateManager(IApplicationContext applicationContext, ITemplateQuerier templateQuerier, ITemplateRepository templateRepository)
  {
    ApplicationContext = applicationContext;
    TemplateQuerier = templateQuerier;
    TemplateRepository = templateRepository;
  }

  public virtual async Task<Template> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid entityId))
    {
      TemplateId templateId = new(ApplicationContext.RealmId, entityId);
      Template? template = await TemplateRepository.LoadAsync(templateId, cancellationToken);
      if (template is not null)
      {
        return template;
      }
    }

    return await TemplateRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, Template.EntityType, idOrUniqueName, propertyName);
  }

  public virtual async Task SaveAsync(Template template, CancellationToken cancellationToken)
  {
    if (template.Changes.Any(change => change is TemplateCreated || change is TemplateUniqueNameChanged))
    {
      TemplateId? conflictId = await TemplateQuerier.FindIdAsync(template.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, template.Id))
      {
        throw new UniqueNameAlreadyUsedException(template, conflictId);
      }
    }

    await TemplateRepository.SaveAsync(template, cancellationToken);
  }
}
