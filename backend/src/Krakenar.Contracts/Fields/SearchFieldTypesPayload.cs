using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Fields;

public record SearchFieldTypesPayload : SearchPayload<FieldTypeSort>
{
  public DataType? DataType { get; set; }
}
