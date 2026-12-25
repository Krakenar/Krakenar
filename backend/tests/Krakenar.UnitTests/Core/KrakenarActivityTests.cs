namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class KrakenarActivityTests
{
  [Fact(DisplayName = "Start: it should create an activity from the Krakenar source.")]
  public void Given_Listener_When_Start_Then_ActivityCreated()
  {
    using ActivityCollector collector = new();

    using (Activity? activity = KrakenarActivity.Start("unit-test"))
    {
      Assert.NotNull(activity);
      Assert.Equal("unit-test", activity.OperationName);
      Assert.Equal(KrakenarActivity.Name, activity.Source.Name);
    }

    Assert.Equal("unit-test", collector.Single("unit-test").OperationName);
  }

  [Fact(DisplayName = "Start: it should create an activity with the requested kind.")]
  public void Given_ClientKind_When_Start_Then_ActivityKindSet()
  {
    using ActivityCollector collector = new();

    using (Activity? activity = KrakenarActivity.Start("smtp-test", ActivityKind.Client))
    {
      Assert.NotNull(activity);
      Assert.Equal(ActivityKind.Client, activity.Kind);
    }

    Assert.Equal(ActivityKind.Client, collector.Single("smtp-test").Kind);
  }

  [Fact(DisplayName = "Fail: it should mark the activity as failed and record the exception.")]
  public void Given_Activity_When_Fail_Then_ErrorStatusAndException()
  {
    using ActivityCollector collector = new();
    InvalidOperationException exception = new("boom");

    using (Activity? activity = KrakenarActivity.Start("unit-test"))
    {
      KrakenarActivity.Fail(activity, exception);
    }

    Activity recorded = collector.Single("unit-test");
    Assert.Equal(ActivityStatusCode.Error, recorded.Status);
    Assert.Equal("boom", recorded.StatusDescription);
    Assert.Contains(recorded.Events, e => e.Name == "exception");
  }

  [Fact(DisplayName = "Fail: it should ignore a null activity.")]
  public void Given_NullActivity_When_Fail_Then_NoThrow()
  {
    KrakenarActivity.Fail(null, new InvalidOperationException("boom"));
  }
}
