using VinLookup.API.Common;

namespace VinLookup.Tests;

public class VinRulesTests
{
    private const string ValidVin = "1HGCM82633A004352";

    [Theory]
    [InlineData("1HGCM82633A004352")]
    [InlineData("1hgcm82633a004352")]
    [InlineData("1HG-CM826-33A-004352")]
    [InlineData(" 1HG CM82633A 004352 ")]
    public void Normalize_ValidInput_ReturnsCleanVin(string input) =>
        Assert.Equal(ValidVin, VinRules.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1HGCM82633A00435")]
    [InlineData("1HGCM82633A0043521")]
    [InlineData("IHGCM82633A004352")]
    [InlineData("1HGCM82633AO04352")]
    [InlineData("1HGCM82633AQ04352")]
    [InlineData("1HGCM82633A00435!")]
    [InlineData("1HGCM82633A00435\u0131")]
    public void Normalize_InvalidInput_ReturnsNull(string? input) =>
        Assert.Null(VinRules.Normalize(input));

    [Theory]
    [InlineData("1HGCM82633A004352")]
    [InlineData("1M8GDM9AXKP042788")]
    [InlineData("11111111111111111")]
    public void IsCheckDigitValid_CorrectDigit_ReturnsTrue(string vin) =>
        Assert.True(VinRules.IsCheckDigitValid(vin));

    [Theory]
    [InlineData("1HGCM82643A004352")]
    [InlineData("1HGCM826X3A004352")]
    public void IsCheckDigitValid_ChangedDigit_ReturnsFalse(string vin) =>
        Assert.False(VinRules.IsCheckDigitValid(vin));
}
