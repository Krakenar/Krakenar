namespace Krakenar.Contracts.Contents;

public class PublishedContentDto
{
  public Guid Id { get; set; }

  public PublishedContentTypeDto ContentType { get; set; } = new();

  public PublishedContentLocaleDto? Invariant { get; set; }
  public List<PublishedContentLocaleDto> Locales { get; set; } = [];

  public override bool Equals(object? obj) => obj is PublishedContentDto content && content.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString()
  {
    string value = $"{base.ToString()} (Id={Id})";
    return Invariant is null ? value : $"{Invariant} | {value}";
  }
}
