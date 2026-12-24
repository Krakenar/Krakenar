using Krakenar.Contracts;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Templates.Queries;

public sealed record ReadTemplateQuery(Guid? Id, string? UniqueName) : IQuery<TemplateDto?>;

internal sealed class ReadTemplateQueryHandler : IQueryHandler<ReadTemplateQuery, TemplateDto?>
{
  private readonly ITemplateQuerier _templateQuerier;

  public ReadTemplateQueryHandler(ITemplateQuerier templateQuerier)
  {
    _templateQuerier = templateQuerier;
  }

  public async Task<TemplateDto?> HandleAsync(ReadTemplateQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, TemplateDto> templates = new(capacity: 2);

    if (query.Id.HasValue)
    {
      TemplateDto? template = await _templateQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (template is not null)
      {
        templates[template.Id] = template;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      TemplateDto? template = await _templateQuerier.ReadAsync(query.UniqueName, cancellationToken);
      if (template is not null)
      {
        templates[template.Id] = template;
      }
    }

    if (templates.Count > 1)
    {
      throw TooManyResultsException<TemplateDto>.ExpectedSingle(templates.Count);
    }

    return templates.Values.SingleOrDefault();
  }
}
