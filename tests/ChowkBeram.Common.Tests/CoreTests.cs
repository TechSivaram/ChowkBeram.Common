using ChowkBeram.Common.Core.Primitives;

namespace ChowkBeram.Common.Tests;

public sealed class CoreTests
{
    [Fact]
    public void ResultFactoryCreatesSuccess()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void ResultFactoryCreatesFailure()
    {
        var result = Result.Failure<int>(new CommonError("sample.failure", "Failed"));

        Assert.False(result.IsSuccess);
        Assert.Equal("sample.failure", result.Error.Code);
    }

    [Fact]
    public void FailureRejectsNoneErrorAndDefaultResultIsNotSuccess()
    {
        Assert.Equal("result.uninitialized", default(Result<int>).Error.Code);
        Assert.False(default(Result<int>).IsSuccess);
        Assert.Throws<ArgumentException>(() => Result.Failure<int>(CommonError.None));
    }

    [Fact]
    public void PaginationValidatesBoundsAndCalculatesSkip()
    {
        var request = new PageRequest(3, 25);
        Assert.Equal(50, request.Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(1, 501));
    }
}
