using Krakenar.Core.Templates.Events;

namespace Krakenar.Core.Templates;

public interface ITemplateManager
{
  Task SaveAsync(Template template, CancellationToken cancellationToken = default);
}

public class TemplateManager : ITemplateManager
{
  protected virtual ITemplateQuerier TemplateQuerier { get; }
  protected virtual ITemplateRepository TemplateRepository { get; }

  public TemplateManager(ITemplateQuerier templateQuerier, ITemplateRepository templateRepository)
  {
    TemplateQuerier = templateQuerier;
    TemplateRepository = templateRepository;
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
