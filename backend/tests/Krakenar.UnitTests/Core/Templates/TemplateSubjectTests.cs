using FluentValidation;

namespace Krakenar.Core.Templates;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateSubjectTests
{
  [Fact(DisplayName = "ctor: it should trim and store a valid subject.")]
  public void Given_ValidSubject_When_ctor_Then_TrimmedAndStored()
  {
    TemplateSubject subject = new("  Welcome to Krakenar!  ");

    Assert.Equal("Welcome to Krakenar!", subject.Value);
    Assert.Equal("Welcome to Krakenar!", subject.ToString());
  }

  [Theory(DisplayName = "ctor: it should throw ValidationException when empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TemplateSubject(value));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TemplateSubject.Value) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "ctor: it should enforce MaximumLength boundary.")]
  public void Given_AtAndOverMaxLength_When_ctor_Then_BoundaryEnforced()
  {
    string atMax = new('a', TemplateSubject.MaximumLength);
    string overMax = new('a', TemplateSubject.MaximumLength + 1);

    TemplateSubject valid = new(atMax);
    Assert.Equal(atMax, valid.Value);

    ValidationException exception = Assert.Throws<ValidationException>(() => new TemplateSubject(overMax));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TemplateSubject.Value) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Equals & GetHashCode: it should compare subjects by value.")]
  public void Given_Subjects_When_Equals_Then_ComparedByValue()
  {
    TemplateSubject first = new("Reset Password");
    TemplateSubject same = new("  Reset Password  ");
    TemplateSubject other = new("Welcome");

    Assert.Equal(first, same);
    Assert.Equal(first.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(first, other);
    Assert.False(first.Equals(null));
  }
}
