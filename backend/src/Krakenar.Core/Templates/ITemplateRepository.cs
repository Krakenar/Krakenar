namespace Krakenar.Core.Templates;

public interface ITemplateRepository
{
  Task<Template?> LoadAsync(TemplateId id, CancellationToken cancellationToken = default);
  Task<Template?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Template>> LoadAsync(IEnumerable<TemplateId> ids, CancellationToken cancellationToken = default);

  Task SaveAsync(Template template, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Template> templates, CancellationToken cancellationToken = default);
}
