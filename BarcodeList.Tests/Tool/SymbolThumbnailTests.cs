using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using Xunit;
using ZXing.Common;
using ZXing.Net.Maui;

namespace BarcodeList.Tests.Tool;

public class SymbolThumbnailTests
{
    public static TheoryData<BarcodeFormat> AllFormats =>
        new(BarcodeFormatCatalog.All.Select(f => f.Format));

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void Encode_ReturnsSymbolWithoutQuietZone_ForEveryCatalogSample(BarcodeFormat format)
    {
        var definition = BarcodeFormatCatalog.Find(format)!;

        var matrix = SymbolThumbnail.Encode(definition.SampleValue, format);

        Assert.NotNull(matrix);
        // 余白が残っていると、一覧で図柄の左端が揃わない
        Assert.True(HasBlackInColumn(matrix!, 0), "左端に余白が残っている");
        Assert.True(HasBlackInColumn(matrix!, matrix!.Width - 1), "右端に余白が残っている");
    }

    [Fact]
    public void Encode_ReturnsMatrix_ForGs1Value()
    {
        Assert.NotNull(SymbolThumbnail.Encode("0104912345678904", BarcodeFormat.Code128, isGs1: true));
    }

    [Theory]
    [InlineData("", BarcodeFormat.QrCode)]
    [InlineData(null, BarcodeFormat.QrCode)]
    [InlineData("日本語", BarcodeFormat.Code39)] // 形式に合わない値でも例外にせずnullを返す
    [InlineData("12", BarcodeFormat.Ean13)]
    public void Encode_ReturnsNull_WhenValueCannotBeEncoded(string? value, BarcodeFormat format)
    {
        Assert.Null(SymbolThumbnail.Encode(value, format));
    }

    [Fact]
    public void Layout_FillsWholeArea_WhenAspectIsNotKept()
    {
        var bars = SymbolThumbnail.Layout(Matrix("101"), width: 300, height: 50, minModuleLength: 2, keepAspect: false);

        Assert.Equal([new(0, 0, 100, 50), new(200, 0, 100, 50)], bars);
    }

    [Fact]
    public void Layout_SnapsEdgesToWholePixels_AndLeavesNoGapBetweenRows()
    {
        // 10px / 3モジュールは割り切れない。境界を丸めて共有しないと、行の間に白い筋が出る
        var bars = SymbolThumbnail.Layout(Matrix("1", "1", "1"), width: 10, height: 10, minModuleLength: 1, keepAspect: false);

        Assert.Equal([new(0, 0, 10, 3), new(0, 3, 10, 4), new(0, 7, 10, 3)], bars);
    }

    [Fact]
    public void Layout_CropsRightEdge_WhenModulesWouldBeTooThin()
    {
        // 8モジュールを8pxに入れると1px幅になり灰色に潰れて見えるため、2px幅を保って入る分だけ描く
        var bars = SymbolThumbnail.Layout(Matrix("10110111"), width: 8, height: 4, minModuleLength: 2, keepAspect: false);

        Assert.Equal([new(0, 0, 2, 4), new(4, 0, 4, 4)], bars);
    }

    [Fact]
    public void Layout_KeepsModulesSquare_WhenAspectIsKept()
    {
        var bars = SymbolThumbnail.Layout(Matrix("10", "01"), width: 40, height: 20, minModuleLength: 2, keepAspect: true);

        Assert.Equal([new(0, 0, 10, 10), new(10, 10, 10, 10)], bars);
    }

    [Fact]
    public void Layout_ReturnsNothing_WhenAreaIsEmpty()
    {
        Assert.Empty(SymbolThumbnail.Layout(Matrix("1"), width: 0, height: 20, minModuleLength: 2, keepAspect: false));
    }

    private static bool HasBlackInColumn(BitMatrix matrix, int x) =>
        Enumerable.Range(0, matrix.Height).Any(y => matrix[x, y]);

    private static BitMatrix Matrix(params string[] rows)
    {
        var matrix = new BitMatrix(rows[0].Length, rows.Length);
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
                matrix[x, y] = rows[y][x] == '1';
        return matrix;
    }
}
