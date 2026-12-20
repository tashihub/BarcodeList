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
        // 表示領域の高さ700から上下の余白を引いた長さまで広げる
        var expected = 700 - 2 * BarcodeLayout.RotatedVerticalMargin;

        Assert.Equal(expected, BarcodeLayout.RotatedLength(700));
    }

    [Theory]
    [InlineData(621, 88, 300, 3.0, 533)]   // 5px→5px: 太さが変わらないので、ボタンの分を空ける
    [InlineData(621, 88, 420, 3.0, 573)]   // 4px→3px: 細くなるので、高さいっぱいまで使う
    [InlineData(621, 88, 170, 3.0, 533)]   // 10px→9px: 細くなっても十分太いので、ボタンの分を空ける
    [InlineData(621, 20, 300, 3.0, 573)]   // 空ける高さが上下の余白より小さい場合は、余白を優先する
    [InlineData(100, 200, 80, 3.0, 52)]    // 空けると長さが残らない場合は、高さいっぱいまで使う
    [InlineData(100, 80, 150, 1.0, 52)]    // 空けると1モジュール1pxでも収まらない場合も同様
    public void RotatedLength_ReservesHeightOnlyWhenBarsStayReadable(
        double viewportHeight, double reservedHeight, int moduleCount, double density, double expected)
    {
        Assert.Equal(expected, BarcodeLayout.RotatedLength(viewportHeight, reservedHeight, moduleCount, density));
    }

    [Fact]
    public void RotatedRendering_LongBarcode_FitsWithinViewportIncludingQuietZones()
    {
        // 実機の表示領域(607dp)で40文字のCode128(余白込み462モジュール)を回転表示する場合。
        // 最小バー幅(1.5dp)を優先すると693dpになって画面からはみ出し、両端の余白(クワイエットゾーン)が
        // 切れていたため、余白込みで表示領域に収まることを確認する
        var matrix = EncodeCode128("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789ABCD");
        const double viewportHeight = 607;

        var length = BarcodeLayout.RotatedLength(viewportHeight);
        var (moduleLength, offset) = BarcodeLayout.FitModulesToPixels(length, matrix.Width, 3.0);

        Assert.True(length <= viewportHeight);
        Assert.True(offset + moduleLength * matrix.Width <= length);
    }

    [Theory]
    [InlineData(602, 495, 3.0)]  // 実機(480dpi)で40文字のCode128を回転表示
    [InlineData(602, 275, 2.75)]
    [InlineData(250, 115, 2.0)]
    public void FitModulesToPixels_UsesLargestWholePixelModuleCenteredInLength(double length, int moduleCount, double density)
    {
        var (moduleLength, offset) = BarcodeLayout.FitModulesToPixels(length, moduleCount, density);

        var modulePx = moduleLength * density;
        var offsetPx = offset * density;
        var lengthPx = length * density;

        // 1モジュールと開始位置が物理ピクセル境界に揃う(小数ピクセルだとバー幅が不揃いになる)
        Assert.Equal(Math.Round(modulePx), modulePx, 6);
        Assert.Equal(Math.Round(offsetPx), offsetPx, 6);

        // 表示領域に収まる最大の整数ピクセル幅
        Assert.True(modulePx * moduleCount <= lengthPx);
        Assert.True((modulePx + 1) * moduleCount > lengthPx);

        // 余りは両端にほぼ均等に配分
        var remainderPx = lengthPx - modulePx * moduleCount;
        Assert.InRange(offsetPx, remainderPx / 2 - 1, remainderPx / 2);
    }

    [Fact]
    public void BlackRuns_MergesConsecutiveBlackModules()
    {
        // 黒 白 黒 黒 黒 白 白 黒
        var matrix = new ZXing.Common.BitMatrix(8, 1);
        foreach (var x in new[] { 0, 2, 3, 4, 7 })
            matrix[x, 0] = true;

        var runs = BarcodeLayout.BlackRuns(matrix, 0).ToList();

        Assert.Equal(new[] { (0, 1), (2, 3), (7, 1) }, runs);
    }

    [Theory]
    [InlineData("ABCDEFGHIJKLMNOPQRST", 3.0)]                     // 20文字
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMN", 3.0)] // 40文字
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMN", 2.75)]
    public void RotatedRendering_LongCode128_CanBeDecoded(string value, double density)
    {
        var matrix = EncodeCode128(value);
        var length = BarcodeLayout.RotatedLength(viewportHeight: 607); // 実機の表示領域の高さ

        var pixels = Rasterize(matrix, length, density);

        Assert.Equal(value, Decode(pixels));
    }

    /// <summary>
    /// 回転表示(BarcodeResultView)と同じ設定でCode128をエンコードする。
    /// </summary>
    private static ZXing.Common.BitMatrix EncodeCode128(string value) => new ZXing.BarcodeWriterGeneric
    {
        Format = ZXing.BarcodeFormat.CODE_128,
        Options = new ZXing.Common.EncodingOptions { Margin = 10 }
    }.Encode(value);

    /// <summary>
    /// BitMatrixDrawableと同じ計算(FitModulesToPixels + BlackRuns)で、読み取り方向の1行を物理ピクセルに塗る。
    /// </summary>
    private static bool[] Rasterize(ZXing.Common.BitMatrix matrix, double length, double density)
    {
        var pixels = new bool[(int)Math.Round(length * density)];
        var (moduleLength, offset) = BarcodeLayout.FitModulesToPixels(length, matrix.Width, density);

        foreach (var (start, count) in BarcodeLayout.BlackRuns(matrix, 0))
        {
            var from = (int)Math.Round((offset + start * moduleLength) * density);
            var to = (int)Math.Round((offset + (start + count) * moduleLength) * density);
            for (var p = from; p < to; p++)
                pixels[p] = true;
        }

        return pixels;
    }

    private static string? Decode(bool[] blackPixels)
    {
        const int rows = 20;
        var luminances = new byte[blackPixels.Length * rows];
        for (var r = 0; r < rows; r++)
            for (var p = 0; p < blackPixels.Length; p++)
                luminances[r * blackPixels.Length + p] = blackPixels[p] ? (byte)0 : (byte)255;

        var reader = new ZXing.BarcodeReaderGeneric
        {
            Options = new ZXing.Common.DecodingOptions
            {
                PossibleFormats = new[] { ZXing.BarcodeFormat.CODE_128 },
                TryHarder = true,
            }
        };

        var source = new ZXing.RGBLuminanceSource(luminances, blackPixels.Length, rows, ZXing.RGBLuminanceSource.BitmapFormat.Gray8);
        return reader.Decode(source)?.Text;
    }
}
