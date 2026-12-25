namespace Krakenar.Core;

public static class KrakenarActivity
{
  public const string Name = "Krakenar";

  private static ActivitySource Source { get; } = new(Name);

  public static Activity? Start(string name) => Source.StartActivity(name);
  public static Activity? Start(string name, ActivityContext linkedContext)
  {
    if (linkedContext == default)
    {
      return Start(name);
    }

    return Source.StartActivity(name, ActivityKind.Internal, parentContext: default, links: [new ActivityLink(linkedContext)]);
  }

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
