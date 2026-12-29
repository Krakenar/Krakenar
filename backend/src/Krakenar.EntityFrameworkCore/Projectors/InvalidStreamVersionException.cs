using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class InvalidStreamVersionException : ConflictException
{
  public InvalidStreamVersionException(AggregateEntity aggregate, long expectedVersion)
    : this(aggregate.StreamId, expectedVersion, aggregate.Version)
  {
  }

  public InvalidStreamVersionException(string streamId, long expectedVersion, long? actualVersion = null)
    : base("The specified stream version was not unexpected.")
  {
    Data["StreamId"] = streamId;
    Data["ExpectedVersion"] = expectedVersion;
    Data["ActualVersion"] = actualVersion;
  }
}
