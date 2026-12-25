namespace Krakenar.Core;

public static class KrakenarActivity
{
  public const string Name = "Krakenar";

  private static ActivitySource Source { get; } = new(Name);

  public static Activity? Start(string name) => Source.StartActivity(name);

  public static void Fail(Activity? activity, Exception exception)
  {
    if (activity is null)
    {
      return;
    }

    activity.SetStatus(ActivityStatusCode.Error, exception.Message);
    activity.AddException(exception);
  }
}
