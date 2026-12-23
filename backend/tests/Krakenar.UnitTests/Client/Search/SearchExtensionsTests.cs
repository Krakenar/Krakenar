using Krakenar.Client.Search;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Search;

[Trait(Traits.Category, Categories.Unit)]
public class SearchExtensionsTests
{
  [Fact(DisplayName = "ToQueryParameters: it should map identifiers, encoded terms, search mode, sort, offset and limit.")]
  public void Given_SearchPayload_When_ToQueryParameters_Then_Mapped()
  {
    Guid id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    SearchRealmsPayload payload = new()
    {
      Ids = [id],
      Search = new TextSearch(["acme corp", "a+b"], SearchMode.Any),
      Sort = [new SortOption<RealmSort>(RealmSort.DisplayName, SortDirection.Descending), new SortOption<RealmSort>(RealmSort.UniqueSlug)],
      Offset = 10,
      Limit = 25
    };

    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();

    Assert.Equal([id], parameters["ids"]);
    Assert.Equal(["acme+corp", "a%2Bb"], parameters["search"]);
    Assert.Equal([SearchMode.Any], parameters["search_mode"]);
    Assert.Equal(["-DisplayName", "+UniqueSlug"], parameters["sort"]);
    Assert.Equal([10], parameters["offset"]);
    Assert.Equal([25], parameters["limit"]);
  }

  [Fact(DisplayName = "ToQueryParameters: it should emit empty collections and default paging for a blank payload.")]
  public void Given_EmptyPayload_When_ToQueryParameters_Then_Defaults()
  {
    Dictionary<string, List<object?>> parameters = new SearchRealmsPayload().ToQueryParameters();

    Assert.Empty(parameters["ids"]);
    Assert.Empty(parameters["search"]);
    Assert.Equal([SearchMode.All], parameters["search_mode"]);
    Assert.Empty(parameters["sort"]);
    Assert.Equal([0], parameters["offset"]);
    Assert.Equal([0], parameters["limit"]);
  }

  [Fact(DisplayName = "ToQueryParameters: it should throw when a sort direction is not valid.")]
  public void Given_InvalidSortDirection_When_ToQueryParameters_Then_ArgumentOutOfRangeException()
  {
    SearchRealmsPayload payload = new()
    {
      Sort = [new SortOption<RealmSort>(RealmSort.DisplayName, (SortDirection)42)]
    };

    ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => payload.ToQueryParameters());
    Assert.Equal("option", exception.ParamName);
    Assert.Contains("The sort direction '42' is not valid.", exception.Message);
  }

  [Fact(DisplayName = "ToQueryString: it should join cleaned keys and values, skipping blanks.")]
  public void Given_MixedParameters_When_ToQueryString_Then_Joined()
  {
    Dictionary<string, List<object?>> parameters = new()
    {
      ["  ids  "] = [Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), null, "  "],
      ["   "] = ["ignored"],
      ["search"] = ["acme", ""],
      ["limit"] = [10]
    };

    string? query = parameters.ToQueryString();

    Assert.Equal("ids=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa&search=acme&limit=10", query);
  }

  [Fact(DisplayName = "ToQueryString: it should return null when every parameter is blank.")]
  public void Given_BlankParameters_When_ToQueryString_Then_Null()
  {
    Dictionary<string, List<object?>> parameters = new()
    {
      ["ids"] = [],
      ["search"] = [null, "  "],
      ["  "] = ["value"]
    };

    Assert.Null(parameters.ToQueryString());
  }

  [Fact(DisplayName = "ToQueryString: it should return a single pair without a trailing separator.")]
  public void Given_SingleParameter_When_ToQueryString_Then_SinglePair()
  {
    Dictionary<string, List<object?>> parameters = new()
    {
      ["limit"] = [1]
    };

    Assert.Equal("limit=1", parameters.ToQueryString());
  }
}
