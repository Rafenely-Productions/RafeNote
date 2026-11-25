using RafeNote.Core.Common;

namespace RafeNote.Tests.Core;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldSetIsSuccessTrueAndNullError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_ShouldSetIsFailureTrueAndErrorMessage()
    {
        var result = Result.Failure("Validation failed.");

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal("Validation failed.", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Failure_WithEmptyError_ShouldThrowArgumentException(string invalidError)
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(invalidError));
        Assert.Throws<ArgumentException>(() => Result<int>.Failure(invalidError));
    }

    [Fact]
    public void GenericSuccess_ShouldExposeValueAndNullError()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void GenericFailure_ShouldExposeDefaultValueAndError()
    {
        var result = Result.Failure<string>("Something went wrong.");

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Null(result.Value);
        Assert.Equal("Something went wrong.", result.Error);
    }
}
