using Krakenar.Contracts;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Krakenar.Host.OpenApi;

internal sealed class AddHeaderParameters : IOperationFilter
{
  public void Apply(OpenApiOperation operation, OperationFilterContext context)
  {
    if (operation.Parameters is not null)
    {
      operation.Parameters.Add(new OpenApiParameter
      {
        In = ParameterLocation.Header,
        Name = Headers.Realm,
        Description = "Enter your realm ID or unique slug in the input below:"
      });
      operation.Parameters.Add(new OpenApiParameter
      {
        In = ParameterLocation.Header,
        Name = Headers.Subject,
        Description = "Enter your user ID or unique name/email in the input below:"
      });
    }
  }
}
