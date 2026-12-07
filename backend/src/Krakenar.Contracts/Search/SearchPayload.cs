namespace Krakenar.Contracts.Search;

public record SearchPayload<T> where T : struct, Enum
{
  public List<Guid> Ids { get; set; } = [];
  public TextSearch Search { get; set; } = new();

  public List<SortOption<T>> Sort { get; set; } = [];

  public int Offset { get; set; }
  public int Limit { get; set; }
}
