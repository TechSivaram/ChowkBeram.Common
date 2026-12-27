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

    [Fact]
    public void SkipAcceptsLastValidOffsetAndRejectsFirstOverflow()
    {
        Assert.Equal(int.MaxValue - 1, new PageRequest(1073741824, 2).Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(1073741825, 2));
        Assert.Equal(int.MaxValue - 1, new PageRequest(int.MaxValue, 1).Skip);
        Assert.Equal(2147483500, new PageRequest(4294968, 500).Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(4294969, 500));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(int.MaxValue, 500));
    }

    [Theory]
    [InlineData(0, 1, 1, 1)]
    [InlineData(1, 0, 0, 0)]
    [InlineData(1, 501, 0, 0)]
    [InlineData(1, 1, -1, 0)]
    [InlineData(2, 5, 0, 0)]
    [InlineData(3, 5, 10, 0)]
    [InlineData(1, 2, 4, 3)]
    [InlineData(1, 2, 4, 1)]
    [InlineData(2, 2, 3, 2)]
    [InlineData(1, 2, 0, 1)]
    public void PageResultRejectsInconsistentData(int page, int size, long total, int count)
    {
        Assert.ThrowsAny<ArgumentException>(() => new PageResult<int>(new int[count], page, size, total));
    }

    [Fact]
    public void PageResultValidatesAndSnapshotsItems()
    {
        Assert.Throws<ArgumentNullException>(() => new PageResult<int>(null!, 1, 1, 0));
        var values = new List<int> { 42 };
        var last = new PageResult<int>(values, 3, 2, 5);
        values.Clear();
        Assert.Equal(42, Assert.Single(last.Items));
        Assert.Equal(3, last.Page);
        Assert.Equal(2, last.PageSize);
        Assert.Equal(5, last.TotalCount);
        Assert.Equal(3, last.TotalPages);
        Assert.Equal(0, new PageResult<int>([], 1, 50, 0).TotalPages);
        Assert.Equal(2, new PageResult<int>([1, 2], 2, 2, 4).TotalPages);
        Assert.Equal(long.MaxValue, new PageResult<int>([1], 1, 1, long.MaxValue).TotalPages);
        Assert.Equal(1L << 62, new PageResult<int>([1, 2], 1, 2, long.MaxValue).TotalPages);
    }
}
