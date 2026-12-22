using Krakenar.Contracts.Sessions;

namespace Krakenar.Contracts.Dashboard;

public class StatisticsDto
{
  public int RealmCount { get; set; }
  public int UserCount { get; set; }
  public int SessionCount { get; set; }
  public int MessageCount { get; set; }
  public int ContentCount { get; set; }

  public List<SessionDto> Sessions { get; set; } = [];
}
