using Krakenar.Contracts.Fields;
using Krakenar.Web.Models.Search;
using Microsoft.AspNetCore.Mvc;
using DataType = Krakenar.Contracts.Fields.DataType;

namespace Krakenar.Web.Models.FieldType;

public sealed record SearchFieldTypesParameters : SearchParameters
{
  [FromQuery(Name = "type")]
  public DataType? DataType { get; set; }

  public SearchFieldTypesPayload ToPayload()
  {
    SearchFieldTypesPayload payload = new()
    {
      DataType = DataType
    };
    Fill(payload);
    return payload;
  }
}
