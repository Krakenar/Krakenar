using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Fields.Queries;

public sealed record ReadFieldTypeQuery(Guid? Id, string? UniqueName) : IQuery<FieldTypeDto?>;

internal sealed class ReadFieldTypeQueryHandler : IQueryHandler<ReadFieldTypeQuery, FieldTypeDto?>
{
  private readonly IFieldTypeQuerier _fieldTypeQuerier;

  public ReadFieldTypeQueryHandler(IFieldTypeQuerier fieldTypeQuerier)
  {
    _fieldTypeQuerier = fieldTypeQuerier;
  }

  public async Task<FieldTypeDto?> HandleAsync(ReadFieldTypeQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, FieldTypeDto> fieldTypes = new(capacity: 2);

    if (query.Id.HasValue)
    {
      FieldTypeDto? fieldType = await _fieldTypeQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (fieldType is not null)
      {
        fieldTypes[fieldType.Id] = fieldType;
      }
    }

    if (!string.IsNullOrWhiteSpace(query.UniqueName))
    {
      FieldTypeDto? fieldType = await _fieldTypeQuerier.ReadAsync(query.UniqueName, cancellationToken);
      if (fieldType is not null)
      {
        fieldTypes[fieldType.Id] = fieldType;
      }
    }

    if (fieldTypes.Count > 1)
    {
      throw TooManyResultsException<FieldTypeDto>.ExpectedSingle(fieldTypes.Count);
    }

    return fieldTypes.Values.SingleOrDefault();
  }
}
