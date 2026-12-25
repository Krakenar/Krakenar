namespace Krakenar.Infrastructure.Messages.SmtpProvider;

internal static class SmtpMetrics
{
  public const string MeterName = "Krakenar.Smtp";

  private static Meter Meter { get; } = new(MeterName);
  private static Histogram<double> Duration { get; } = Meter.CreateHistogram<double>("smtp.client.operation.duration", unit: "s");
  private static Counter<long> Failures { get; } = Meter.CreateCounter<long>("smtp.client.operation.failed");

  public static void Record(string operation, TimeSpan duration, bool succeeded)
  {
    TagList tags =
    [
      new("smtp.operation", operation),
      new("outcome", succeeded ? "success" : "error")
    ];
    Duration.Record(duration.TotalSeconds, tags);
    if (!succeeded)
    {
      Failures.Add(1, tags);
    }
  }
}
