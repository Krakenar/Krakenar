using Krakenar.Contracts.Configuration;

namespace Krakenar.Core.Caching;

public interface ICacheService
{
  ConfigurationDto? Configuration { get; set; }
}
