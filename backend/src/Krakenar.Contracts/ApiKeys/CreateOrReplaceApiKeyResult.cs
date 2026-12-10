namespace Krakenar.Contracts.ApiKeys;

public sealed record CreateOrReplaceApiKeyResult(ApiKeyDto ApiKey, bool Created);
