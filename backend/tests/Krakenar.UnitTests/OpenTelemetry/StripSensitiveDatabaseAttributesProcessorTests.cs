namespace Krakenar.OpenTelemetry;

[Trait(Traits.Category, Categories.Unit)]
public class StripSensitiveDatabaseAttributesProcessorTests
{
  [Fact(DisplayName = "OnEnd: it should remove SQL text attributes from the activity.")]
  public void Given_DatabaseTags_When_OnEnd_Then_SqlTextRemoved()
  {
    using Activity activity = new("db");
    activity.SetTag("db.query.text", "SELECT 1");
    activity.SetTag("db.statement", "SELECT 1");
    activity.SetTag("db.system", "postgresql");

    new StripSensitiveDatabaseAttributesProcessor().OnEnd(activity);

    Assert.Null(activity.GetTagItem("db.query.text"));
    Assert.Null(activity.GetTagItem("db.statement"));
    Assert.Equal("postgresql", activity.GetTagItem("db.system"));
  }

  [Fact(DisplayName = "OnEnd: it should leave an activity unchanged when SQL text attributes are absent.")]
  public void Given_NoDatabaseTags_When_OnEnd_Then_ActivityUnchanged()
  {
    using Activity activity = new("db");
    activity.SetTag("db.system", "postgresql");

    new StripSensitiveDatabaseAttributesProcessor().OnEnd(activity);

    Assert.Null(activity.GetTagItem("db.query.text"));
    Assert.Null(activity.GetTagItem("db.statement"));
    Assert.Equal("postgresql", activity.GetTagItem("db.system"));
  }
}
