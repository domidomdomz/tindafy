using Tindafy.Api.Common.Errors;

namespace Tindafy.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_holds_value_and_is_marked_successful()
    {
        var result = Result<int>.Success(42);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_holds_domain_error_with_expected_status_code()
    {
        var result = Result<int>.Failure(DomainError.Conflict("stock.insufficient", "Not enough stock."));
        Assert.False(result.IsSuccess);
        Assert.Equal(409, result.Error!.StatusCode);
        Assert.Equal("stock.insufficient", result.Error.Code);
    }
}