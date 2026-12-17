namespace Krakenar.Contracts.Fields.Settings;

public interface ISelectOption
{
  string Text { get; }
  string? Value { get; }
  string? Label { get; }
  bool IsDisabled { get; }
}

public record SelectOptionDto : ISelectOption
{
  public string Text { get; set; } = string.Empty;
  public string? Value { get; set; }
  public string? Label { get; set; }
  public bool IsDisabled { get; set; }

  public SelectOptionDto()
  {
  }

  public SelectOptionDto(ISelectOption option) : this(option.Text, option.Value, option.Label, option.IsDisabled)
  {
  }

  public SelectOptionDto(string text, string? value = null, string? label = null, bool isDisabled = false)
  {
    Text = text;
    Value = value;
    Label = label;
    IsDisabled = isDisabled;
  }
}
