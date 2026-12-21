using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class MoneyRoundingTests
{
    [Theory]
    [InlineData(10.004, 10.00)]
    [InlineData(10.005, 10.01)]
    [InlineData(10.015, 10.02)]
    [InlineData(-1.005, -1.01)]
    public void ToDisplay_rounds_away_from_zero_to_two_places(decimal input, decimal expected)
    {
        Assert.Equal(expected, MoneyRounding.ToDisplay(input));
    }
}
