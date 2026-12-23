using Krakenar.Contracts.Search;
using Logitar;

namespace Krakenar.Client.Search;

internal static class SearchExtensions
{
  public static Dictionary<string, List<object?>> ToQueryParameters<T>(this SearchPayload<T> payload) where T : struct, Enum
  {
    Dictionary<string, List<object?>> parameters = [];

    parameters["ids"] = payload.Ids.Select(id => (object?)id).ToList();
    parameters["search"] = payload.Search.Terms.Select(term => (object?)WebUtility.UrlEncode(term)).ToList();
    parameters["search_mode"] = [payload.Search.Mode];
    parameters["sort"] = payload.Sort.Select(sort => (object?)EncodeSort(sort)).ToList();
    parameters["offset"] = [payload.Offset];
    parameters["limit"] = [payload.Limit];

    return parameters;
  }
  private static string? EncodeSort<T>(SortOption<T> option) where T : struct, Enum => option.Direction switch
  {
    SortDirection.Ascending => $"+{option.Field}",
    SortDirection.Descending => $"-{option.Field}",
    _ => throw new ArgumentOutOfRangeException(nameof(option), $"The sort direction '{option.Direction}' is not valid."),
  };

  public static string? ToQueryString(this IEnumerable<KeyValuePair<string, List<object?>>> parameters)
  {
    List<string> formatted = [];

    foreach (KeyValuePair<string, List<object?>> parameter in parameters)
    {
      string? key = parameter.Key?.CleanTrim();
      if (key is not null)
      {
        foreach (object? rawValue in parameter.Value)
        {
          string? value = rawValue?.ToString()?.CleanTrim();
          if (value is not null)
          {
            formatted.Add(string.Join('=', key, value));
          }
        }
      }
    }

    return formatted.Count < 1 ? null : string.Join('&', formatted);
  }
}
