namespace Krakenar.Contracts.Fields;

public record SwapFieldDefinitionsPayload
{
  public string First { get; set; } = string.Empty;
  public string Second { get; set; } = string.Empty;

  public SwapFieldDefinitionsPayload()
  {
  }

  public SwapFieldDefinitionsPayload(string first, string second)
  {
    First = first;
    Second = second;
  }
}
