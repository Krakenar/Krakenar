namespace Krakenar.Core;

public class QueryBus : Logitar.CQRS.QueryBus
{
  public QueryBus(IServiceProvider serviceProvider) : base(serviceProvider)
  {
  }
}
