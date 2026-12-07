namespace Krakenar.Contracts.Search;

public record TextSearch
{
  public List<string> Terms { get; set; } = [];
  public SearchMode Mode { get; set; }

  public TextSearch()
  {
  }

  public TextSearch(IEnumerable<string> terms, SearchMode mode = SearchMode.All)
  {
    Terms.AddRange(terms);
    Mode = mode;
  }
}
