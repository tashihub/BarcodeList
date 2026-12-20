using BarcodeList.Tool;
using Xunit;

namespace BarcodeList.Tests.Tool;

public class CommonTests
{
    [Theory]
    [InlineData("400638133393", 1)] // 実在するEAN-13(4006381333931)のデータ桁での検証
    [InlineData("000000000000", 0)]
    public void CalculateMod10CheckDigit_ReturnsExpectedDigit(string dataDigits, int expected)
    {
        var result = Common.CalculateMod10CheckDigit(dataDigits);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("ABC123")]
    [InlineData("")]
    [InlineData("!@#$%^&*()")]
    public void IsAsciiOnly_ReturnsTrue_ForAsciiOnlyInput(string value)
    {
        Assert.True(Common.IsAsciiOnly(value));
    }

    [Theory]
    [InlineData("日本語")]
    [InlineData("ABC日本語")]
    public void IsAsciiOnly_ReturnsFalse_ForNonAsciiInput(string value)
    {
        Assert.False(Common.IsAsciiOnly(value));
    }

    [Theory]
    [InlineData(2026, 12, 20, 8, 5, "8:05")]    // 今日は時刻
    [InlineData(2026, 12, 19, 23, 59, "12/19")] // 今年は月日
    [InlineData(2025, 1, 2, 3, 4, "2025/1/2")]  // 去年以前は年も
    public void FormatShortDate_ShowsOnlyWhatIsNeeded(int year, int month, int day, int hour, int minute, string expected)
    {
        var now = new DateTime(2026, 12, 20, 12, 0, 0);

        Assert.Equal(expected, Common.FormatShortDate(new DateTime(year, month, day, hour, minute, 0), now));
    }

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://example.com/path?query=1", true)]
    [InlineData("ftp://example.com", false)]
    [InlineData("not a url", false)]
    [InlineData("", false)]
    public void IsWebUrl_DetectsHttpAndHttpsOnly(string value, bool expected)
    {
        Assert.Equal(expected, Common.IsWebUrl(value));
    }
}
