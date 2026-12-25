using OpenTelemetry;

namespace Krakenar.OpenTelemetry;

internal sealed class StripSensitiveDatabaseAttributesProcessor : BaseProcessor<Activity>
{
  public override void OnEnd(Activity activity)
  {
    activity.SetTag("db.query.text", null);
    activity.SetTag("db.statement", null);
  }
}
