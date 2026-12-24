namespace Krakenar.Contracts.Fields.Settings;

public interface INumberSettings
{
  double? MinimumValue { get; }
  double? MaximumValue { get; }
  double? Step { get; }
}

public record NumberSettingsDto : INumberSettings
{
  public double? MinimumValue { get; set; }
  public double? MaximumValue { get; set; }
  public double? Step { get; set; }

  public NumberSettingsDto()
  {
  }

  public NumberSettingsDto(INumberSettings number) : this(number.MinimumValue, number.MaximumValue, number.Step)
  {
  }

  public NumberSettingsDto(double? minimumValue, double? maximumValue, double? step)
  {
    MinimumValue = minimumValue;
    MaximumValue = maximumValue;
    Step = step;
  }
}
