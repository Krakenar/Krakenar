using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields;

public sealed record FieldValueConflict(Guid FieldDefinitionId, ContentId ContentId);
