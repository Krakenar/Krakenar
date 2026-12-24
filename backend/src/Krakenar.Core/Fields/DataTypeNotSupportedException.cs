using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields;

public sealed class DataTypeNotSupportedException : NotSupportedException
{
  public DataTypeNotSupportedException(DataType attemptedDataType)
    : base("The specified data type is not supported.")
  {
    Data["AttemptedDataType"] = attemptedDataType;
  }
}
