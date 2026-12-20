using BarcodeList.Services.CreateServices;
using Xunit;
using ZXing.Net.Maui;

namespace BarcodeList.Tests.Services.CreateServices;

public class BarcodeFormatCatalogTests
{
    [Fact]
    public void Find_ReturnsDefinition_ForEveryCatalogFormat()
    {
        foreach (var definition in BarcodeFormatCatalog.All)
        {
            var found = BarcodeFormatCatalog.Find(definition.Format);

            Assert.NotNull(found);
            Assert.Equal(definition.Format, found!.Format);
        }
    }

    [Fact]
    public void ToZXingFormat_MapsEveryCatalogFormatToSameNamedZXingFormat()
    {
        // 未対応形式はCODE_128へフォールバックするため、全カタログ形式が名前の一致する形式へ変換されることを確認する
        static string Normalize(string name) => name.Replace("_", "").ToLowerInvariant();

        foreach (var definition in BarcodeFormatCatalog.All)
        {
            var zxingFormat = BarcodeFormatCatalog.ToZXingFormat(definition.Format);

            Assert.Equal(Normalize(definition.Format.ToString()), Normalize(zxingFormat.ToString()));
        }
    }

    [Fact]
    public void Find_ReturnsNull_ForUnregisteredFormat()
    {
        // UpcEはこのアプリでは意図的に非対応
        Assert.Null(BarcodeFormatCatalog.Find(BarcodeFormat.UpcE));
    }

    [Fact]
    public void SupportedFormats_IncludesAllCatalogFormats()
    {
        foreach (var definition in BarcodeFormatCatalog.All)
        {
            Assert.True(BarcodeFormatCatalog.SupportedFormats.HasFlag(definition.Format));
        }
    }

    [Fact]
    public void Placeholder_IsValidInput_ForEveryCatalogFormat()
    {
        // 入力例は作成メニューの図柄(SampleValue)にも使うため、そのまま入力して作成できる値でなければならない
        foreach (var definition in BarcodeFormatCatalog.All)
        {
            Assert.Equal("", definition.Validate(definition.Normalize(definition.Placeholder)));
        }
    }

    [Fact]
    public void SampleValue_IncludesCheckDigit_ForFixedLengthFormats()
    {
        Assert.Equal("4901234567894", BarcodeFormatCatalog.Find(BarcodeFormat.Ean13)!.SampleValue);
        Assert.Equal(8, BarcodeFormatCatalog.Find(BarcodeFormat.Ean8)!.SampleValue.Length);
        Assert.Equal(12, BarcodeFormatCatalog.Find(BarcodeFormat.UpcA)!.SampleValue.Length);
    }

    [Fact]
    public void QrCode_Validate_AlwaysSucceeds()
    {
        var qrCode = BarcodeFormatCatalog.Find(BarcodeFormat.QrCode)!;

        Assert.Equal("", qrCode.Validate("any text including 日本語"));
    }

    [Theory]
    [InlineData("490123456789", true)]  // 12桁の数字
    [InlineData("49012345678", false)]  // 桁数不足
    [InlineData("49012345678A", false)] // 数字以外を含む
    public void Ean13_Validate_RequiresTwelveDigits(string value, bool expectedValid)
    {
        var ean13 = BarcodeFormatCatalog.Find(BarcodeFormat.Ean13)!;

        var error = ean13.Validate(value);

        Assert.Equal(expectedValid, string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Ean13_AppendCheckDigit_AppendsCorrectDigit()
    {
        var ean13 = BarcodeFormatCatalog.Find(BarcodeFormat.Ean13)!;

        var finalValue = ean13.AppendCheckDigit!("400638133393");

        Assert.Equal("4006381333931", finalValue);
    }

    [Theory]
    [InlineData("ABC-123", true)]
    [InlineData("abc-123", false)] // Code39は大文字のみ許可(小文字は不可)
    [InlineData("ABC@123", false)] // 未対応の記号
    public void Code39_Validate_ChecksAllowedCharacterSet(string value, bool expectedValid)
    {
        var code39 = BarcodeFormatCatalog.Find(BarcodeFormat.Code39)!;

        var error = code39.Validate(value);

        Assert.Equal(expectedValid, string.IsNullOrEmpty(error));
    }

    [Theory]
    [InlineData("A123456A", true)]
    [InlineData("A123456Z", false)] // Zはスタート/ストップ文字に使えない
    public void Codabar_Validate_ChecksAllowedCharacterSet(string value, bool expectedValid)
    {
        var codabar = BarcodeFormatCatalog.Find(BarcodeFormat.Codabar)!;

        var error = codabar.Validate(value);

        Assert.Equal(expectedValid, string.IsNullOrEmpty(error));
    }

    [Theory]
    [InlineData("12345678", true)]  // 偶数桁
    [InlineData("1234567", false)]  // 奇数桁
    [InlineData("1234567A", false)] // 数字以外を含む
    public void Itf_Validate_RequiresEvenLengthDigitsOnly(string value, bool expectedValid)
    {
        var itf = BarcodeFormatCatalog.Find(BarcodeFormat.Itf)!;

        var error = itf.Validate(value);

        Assert.Equal(expectedValid, string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Code128_Validate_RejectsNonAsciiCharacters()
    {
        var code128 = BarcodeFormatCatalog.Find(BarcodeFormat.Code128)!;

        Assert.Equal("", code128.Validate("ABC123"));
        Assert.NotEqual("", code128.Validate("日本語"));
    }
}
