using BarcodeList.Services.CreateServices;
using ZXing;
using ZXing.Common;

namespace BarcodeList.Tool
{
    /// <summary>黒く塗る矩形(描画先のピクセル単位)。</summary>
    public readonly record struct SymbolBar(double X, double Y, double Width, double Height);

    /// <summary>
    /// 作成メニューや一覧で、説明文やアイコンの代わりに見せる「本物のバーコードの縮小図柄」を作る。
    /// 読み取らせるためのものではないので、枠いっぱいに描くことを優先する
    /// (読み取り用の表示はBarcodeLayoutでバー幅を揃えて描く)。
    /// </summary>
    public static class SymbolThumbnail
    {
        /// <summary>
        /// 余白(クワイエットゾーン)を除いた図柄を返す。その形式にできない値の場合はnull。
        /// </summary>
        public static BitMatrix? Encode(string? value, ZXing.Net.Maui.BarcodeFormat format, bool isGs1 = false)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            try
            {
                var writer = new BarcodeWriterGeneric
                {
                    Format = isGs1 ? BarcodeFormat.CODE_128 : BarcodeFormatCatalog.ToZXingFormat(format),
                    Options = new EncodingOptions { GS1Format = isGs1, Margin = 0 }
                };

                return TrimQuietZone(writer.Encode(value));
            }
            catch (Exception)
            {
                // 入力途中の値や、読み取り専用の古い履歴など、図柄にできない値は珍しくないため呼び出し側で空欄にする
                return null;
            }
        }

        /// <summary>
        /// 図柄を枠いっぱいに描くための矩形を返す。境界はピクセルに揃え、隣り合う矩形と共有して隙間を作らない。
        /// </summary>
        /// <param name="matrix">余白を除いた図柄</param>
        /// <param name="width">枠の幅(ピクセル)</param>
        /// <param name="height">枠の高さ(ピクセル)</param>
        /// <param name="minModuleLength">1モジュールの最小幅(ピクセル)。収まらない長い図柄は右側を切り落とす</param>
        /// <param name="keepAspect">QRコードのように縦横比を保つ図柄かどうか</param>
        public static IReadOnlyList<SymbolBar> Layout(
            BitMatrix matrix, double width, double height, double minModuleLength, bool keepAspect)
        {
            var bars = new List<SymbolBar>();
            if (width <= 0 || height <= 0)
                return bars;

            var scaleX = width / matrix.Width;
            var scaleY = height / matrix.Height;
            if (keepAspect)
                scaleX = scaleY = Math.Min(scaleX, scaleY);
            else
                scaleX = Math.Max(scaleX, minModuleLength);

            var right = Math.Floor(width);
            for (var y = 0; y < matrix.Height; y++)
            {
                var top = Math.Round(y * scaleY);
                var bottom = Math.Round((y + 1) * scaleY);

                foreach (var (start, length) in BarcodeLayout.BlackRuns(matrix, y))
                {
                    var x1 = Math.Round(start * scaleX);
                    if (x1 >= right)
                        break;

                    var x2 = Math.Min(Math.Round((start + length) * scaleX), right);
                    bars.Add(new SymbolBar(x1, top, x2 - x1, bottom - top));
                }
            }

            return bars;
        }

        private static BitMatrix? TrimQuietZone(BitMatrix matrix)
        {
            // [左, 上, 幅, 高さ]。黒が1つも無い場合はnull
            var bounds = matrix.getEnclosingRectangle();
            if (bounds == null)
                return null;

            var trimmed = new BitMatrix(bounds[2], bounds[3]);
            for (var y = 0; y < trimmed.Height; y++)
                for (var x = 0; x < trimmed.Width; x++)
                    if (matrix[bounds[0] + x, bounds[1] + y])
                        trimmed[x, y] = true;

            return trimmed;
        }
    }
}
