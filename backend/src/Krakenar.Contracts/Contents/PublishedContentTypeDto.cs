namespace Krakenar.Contracts.Contents;

public class PublishedContentTypeDto
{
  public Guid Id { get; set; }

  public bool IsInvariant { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  #region TODO(fpion): Fields
  //public int FieldCount { get; set; }
  //public List<FieldDefinitionDto> Fields { get; set; } = [];
  #endregion

  public override bool Equals(object? obj) => obj is PublishedContentTypeDto contentType && contentType.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
