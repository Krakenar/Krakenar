using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields;

public sealed class FieldDataTypeMismatchException : ArgumentException
{
  public FieldDataTypeMismatchException(FieldType fieldType, DataType actualType, string paramName)
    : base("The specified data type was not expected.", paramName)
  {
    Data["RealmId"] = fieldType.RealmId?.ToGuid();
    Data["FieldTypeId"] = fieldType.EntityId;
    Data["ExpectedType"] = fieldType.DataType;
    Data["ActualType"] = actualType;
  }
}
