using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Settings;

public sealed record SelectSettings : FieldTypeSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.Select;

  public IReadOnlyCollection<SelectOption> Options { get; }
  public bool IsMultiple { get; }

  public SelectSettings(IReadOnlyCollection<SelectOption> options, bool isMultiple = false)
  {
    Options = options.ToList().AsReadOnly();
    IsMultiple = isMultiple;
    new Validator().ValidateAndThrow(this);
  }

  public static SelectSettings Create(IEnumerable<ISelectOption> options, bool isMultiple = false)
    => new(options.Select(option => new SelectOption(option.Text, option.Value, option.Label, option.IsDisabled)).ToList(), isMultiple);

  public bool Equals(SelectSettings? other) => other is not null
    && other.Options.SequenceEqual(Options)
    && other.IsMultiple == IsMultiple;
  public override int GetHashCode()
  {
    HashCode hash = new();
    foreach (SelectOption option in Options)
    {
      hash.Add(option);
    }
    hash.Add(IsMultiple);
    return hash.ToHashCode();
  }
  public override string ToString()
  {
    StringBuilder value = new();
    value.Append(GetType()).AppendLine();
    if (Options.Count > 0)
    {
      value.Append(nameof(Options)).Append(':').AppendLine();
      foreach (SelectOption option in Options)
      {
        value.Append(" - ").Append(option).AppendLine();
      }
    }
    value.Append(nameof(IsMultiple)).Append(": ").Append(IsMultiple).AppendLine();
    return value.ToString();
  }

  private sealed class Validator : AbstractValidator<SelectSettings>
  {
    public Validator()
    {
      RuleForEach(x => x.Options).SetValidator(new SelectOptionValidator());
    }
  }
}
