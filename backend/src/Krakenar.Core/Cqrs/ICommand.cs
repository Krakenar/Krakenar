namespace Krakenar.Core.Cqrs;

public interface ICommand : ICommand<Unit>;

public interface ICommand<TResult>;
