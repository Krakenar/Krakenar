namespace Krakenar.Contracts;

public sealed record ErrorDto
{
  public string Code { get; set; } = string.Empty;
  public string Message { get; set; } = string.Empty;
  public Dictionary<string, object?> Data { get; set; } = [];

  public ErrorDto()
  {
  }

  public ErrorDto(string code, string message, IEnumerable<KeyValuePair<string, object?>>? data = null)
  {
    Code = code;
    Message = message;

    if (data is not null)
    {
      foreach (KeyValuePair<string, object?> item in data)
      {
        Data[item.Key] = item.Value;
      }
    }
  }
}
