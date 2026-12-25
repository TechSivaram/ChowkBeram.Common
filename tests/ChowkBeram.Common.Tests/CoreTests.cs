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
}
