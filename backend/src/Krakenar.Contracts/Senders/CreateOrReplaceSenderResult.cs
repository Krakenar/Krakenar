namespace Krakenar.Contracts.Senders;

public record CreateOrReplaceSenderResult(SenderDto Sender, bool Created);
