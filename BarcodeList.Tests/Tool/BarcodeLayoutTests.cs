using BarcodeList.Tool;
using Xunit;
using ZXing.Net.Maui;

namespace BarcodeList.Tests.Tool;

public class BarcodeLayoutTests
{
    [Theory]
    [InlineData(BarcodeFormat.Code39)]
    [InlineData(BarcodeFormat.Code93)]
    [InlineData(BarcodeFormat.Code128)]
    [InlineData(BarcodeFormat.Ean13)]
    [InlineData(BarcodeFormat.Ean8)]
    [InlineData(BarcodeFormat.UpcA)]
    [InlineData(BarcodeFormat.Itf)]
    [InlineData(BarcodeFormat.Codabar)]
    public void CanRotate_ReturnsTrue_ForLinearFormats(BarcodeFormat format)
    {
        Assert.True(BarcodeLayout.CanRotate(format));
    }

    [Theory]
    [InlineData(BarcodeFormat.QrCode)]
    [InlineData(BarcodeFormat.DataMatrix)]
    [InlineData(BarcodeFormat.Aztec)]
    [InlineData(BarcodeFormat.Pdf417)]
    public void CanRotate_ReturnsFalse_For2DFormats(BarcodeFormat format)
    {
        Assert.False(BarcodeLayout.CanRotate(format));
    }

    [Theory]
    [InlineData(200, 299, true)]  // 必要長 200 * 1.5 = 300 > 299
    [InlineData(200, 300, false)] // ちょうど収まる
    [InlineData(100, 300, false)]
    public void NeedsRotation_ComparesMinimumLengthWithAvailableWidth(int moduleCount, double availableWidth, bool expected)
    {
        Assert.Equal(expected, BarcodeLayout.NeedsRotation(moduleCount, availableWidth));
    }

    [Theory]
    [InlineData(100, 300, 150)] // 最小バー幅での長さ(100 * 1.5)が収まるならその長さ
    [InlineData(300, 300, 300)] // 収まらない場合は表示可能幅に切り詰める
    public void HorizontalLength_UsesMinimumLengthClampedToAvailableWidth(int moduleCount, double availableWidth, double expected)
    {
        Assert.Equal(expected, BarcodeLayout.HorizontalLength(moduleCount, availableWidth));
    }

    [Fact]
    public void RotatedLength_FillsViewportHeightMinusMargins()
    {
        // 100モジュール(最小150)なら、表示領域の高さ700から上下の余白を引いた長さまで広げる
        var expected = 700 - 2 * BarcodeLayout.RotatedVerticalMargin;

        Assert.Equal(expected, BarcodeLayout.RotatedLength(100, 700));
    }

    [Fact]
    public void RotatedLength_KeepsMinimumModuleWidth_WhenViewportIsTooShort()
    {
        // 600モジュールは最小900必要。表示領域が足りなくてもバーを細くしすぎない
        Assert.Equal(600 * BarcodeLayout.MinModuleWidth, BarcodeLayout.RotatedLength(600, 700));
    }
}
