namespace Krakenar.Client;

public sealed class KrakenarClientException : Exception
{
  public ApiResult Result
  {
    get => (ApiResult)Data["Result"]!;
    private set => Data["Result"] = value;
  }

  public KrakenarClientException(ApiResult result)
    : base("An unexpected exception occurred from the Krakenar client.")
  {
    Result = result;
  }
}
