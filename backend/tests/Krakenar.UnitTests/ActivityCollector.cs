using Krakenar.Core;

namespace Krakenar;

internal sealed class ActivityCollector : IDisposable
{
  private readonly ActivityListener _listener;
  private readonly List<Activity> _activities = [];

  public IReadOnlyList<Activity> Activities => _activities;

  public ActivityCollector()
  {
    _listener = new ActivityListener
    {
      ShouldListenTo = static source => source.Name == KrakenarActivity.Name,
      Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity =>
      {
        lock (_activities)
        {
          _activities.Add(activity);
        }
      }
    };
    ActivitySource.AddActivityListener(_listener);
  }

  public Activity Single(string operationName)
  {
    return Assert.Single(_activities, activity => activity.OperationName == operationName);
  }

  public void Dispose()
  {
    _listener.Dispose();
    GC.SuppressFinalize(this);
  }
}
