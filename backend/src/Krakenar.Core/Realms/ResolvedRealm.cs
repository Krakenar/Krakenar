using Krakenar.Contracts.Realms;

namespace Krakenar.Core.Realms;

public sealed record ResolvedRealm(RealmDto Value, int RowId, string SigningKey);
