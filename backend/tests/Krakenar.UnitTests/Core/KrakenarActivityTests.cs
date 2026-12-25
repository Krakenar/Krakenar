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

  [Fact(DisplayName = "Start: it should link the activity to the provided context without making it the parent.")]
  public void Given_LinkedContext_When_Start_Then_ActivityLinked()
  {
    using ActivityCollector collector = new();
    ActivityContext linkedContext;
    using (Activity? command = KrakenarActivity.Start("command"))
    {
      Assert.NotNull(command);
      linkedContext = command.Context;
    }

    using (Activity? published = KrakenarActivity.Start("RoleCreated", linkedContext))
    {
      Assert.NotNull(published);
      Assert.Equal(default, published.ParentSpanId);
      ActivityLink link = Assert.Single(published.Links);
      Assert.Equal(linkedContext.TraceId, link.Context.TraceId);
      Assert.Equal(linkedContext.SpanId, link.Context.SpanId);
    }

    Activity recorded = collector.Single("RoleCreated");
    Assert.Equal(linkedContext.TraceId, Assert.Single(recorded.Links).Context.TraceId);
  }

  [Fact(DisplayName = "Start: it should create an unlinked activity when the linked context is the default value.")]
  public void Given_DefaultLinkedContext_When_Start_Then_ActivityUnlinked()
  {
    using ActivityCollector collector = new();

    using (Activity? activity = KrakenarActivity.Start("unit-test", default(ActivityContext)))
    {
      Assert.NotNull(activity);
      Assert.Empty(activity.Links);
    }

    Assert.Empty(collector.Single("unit-test").Links);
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
