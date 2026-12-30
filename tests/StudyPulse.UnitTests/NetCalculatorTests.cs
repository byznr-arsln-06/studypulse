using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Modules.Practice.Services;

namespace StudyPulse.UnitTests;

public sealed class NetCalculatorTests
{
    private readonly NetCalculator _calculator = new();

    [Theory]
    [InlineData(40, 0, 40)]
    [InlineData(30, 4, 29)]
    [InlineData(25, 3, 24.25)]
    [InlineData(10, 2, 9.5)]
    [InlineData(0, 4, -1)]
    public void CalculateNet_ShouldApplyFourWrongOneRightRule(int correct, int wrong, decimal expected)
    {
        var result = _calculator.CalculateNet(correct, wrong);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, -2)]
    public void CalculateNet_ShouldThrowValidationException_WhenCountsAreNegative(int correct, int wrong)
    {
        Assert.Throws<ValidationAppException>(() => _calculator.CalculateNet(correct, wrong));
    }
}
