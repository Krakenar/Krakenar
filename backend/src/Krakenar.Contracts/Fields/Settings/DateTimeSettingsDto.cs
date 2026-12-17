namespace Krakenar.Contracts.Fields.Settings;

public interface IDateTimeSettings
{
  DateTime? MinimumValue { get; }
  DateTime? MaximumValue { get; }
}

public record DateTimeSettingsDto : IDateTimeSettings
{
  public DateTime? MinimumValue { get; set; }
  public DateTime? MaximumValue { get; set; }

  public DateTimeSettingsDto()
  {
  }

  public DateTimeSettingsDto(IDateTimeSettings dateTime) : this(dateTime.MinimumValue, dateTime.MaximumValue)
  {
  }

  public DateTimeSettingsDto(DateTime? minimumValue, DateTime? maximumValue)
  {
    MinimumValue = minimumValue;
    MaximumValue = maximumValue;
  }
}
