namespace Krakenar.Contracts.Users;

public record CreateOrReplaceUserResult(UserDto User, bool Created);
