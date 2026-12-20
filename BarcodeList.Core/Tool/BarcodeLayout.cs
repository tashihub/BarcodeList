using ZXing.Common;
using ZXing.Net.Maui;

namespace BarcodeList.Tool
{
    /// <summary>
    /// 結果画面のバーコードプレビューのサイズ計算。
    /// 桁数の多いバーコードを画面の横幅に押し込むとバー1本が細くなりすぎて読み取れなくなるため、
    /// 90度回転して画面の縦方向を使う「回転表示」のサイズもここで決める。
    /// </summary>
    public static class BarcodeLayout
    {
        /// <summary>
        /// バー1本あたりの最小幅(端末非依存ピクセル)。これを下回るとカメラでの読み取りが困難になる。
        /// </summary>
        public const double MinModuleWidth = 1.5;

        /// <summary>
        /// これだけあれば、さらに太くしても読み取りやすさが変わらないバー1本あたりの幅(端末非依存ピクセル)。
        /// </summary>
        public const double ComfortableModuleWidth = 2;

        /// <summary>
        /// 1次元バーコードの太さ(バーの高さ)方向のサイズ。
        /// </summary>
        public const double BarcodeThickness = 140;

        /// <summary>
        /// 回転表示時にバーコードの上下へ空ける余白。
        /// </summary>
        public const double RotatedVerticalMargin = 24;

        /// <summary>
        /// 回転表示できる形式か。回転して長さが伸びるのは1次元バーコードのみで、
        /// QR等の正方形の2DバーコードやPDF417は回転しても表示幅が広がらないため対象外。
        /// </summary>
        public static bool CanRotate(BarcodeFormat format) => format is
            BarcodeFormat.Code39 or
            BarcodeFormat.Code93 or
            BarcodeFormat.Code128 or
            BarcodeFormat.Ean13 or
            BarcodeFormat.Ean8 or
            BarcodeFormat.UpcA or
            BarcodeFormat.Itf or
            BarcodeFormat.Codabar;

        /// <summary>
        /// 横向きのままでは最小バー幅を確保できない(回転が必要な)長さかどうか。
        /// </summary>
        public static bool NeedsRotation(int moduleCount, double availableWidth)
            => moduleCount * MinModuleWidth > availableWidth;

        /// <summary>
        /// 横向き表示時の長さ。最小バー幅での長さとし、表示可能幅を超える場合は表示可能幅に収める。
        /// </summary>
        public static double HorizontalLength(int moduleCount, double availableWidth)
            => Math.Min(moduleCount * MinModuleWidth, availableWidth);

        /// <summary>
        /// 回転表示時の長さ。画面の表示領域の高さいっぱいまで広げてバーを太くする。
        /// 画面からはみ出すと、カメラで両端の余白(クワイエットゾーン)を含む全体を一度に写せず読み取れないため、
        /// 桁数が多く最小バー幅を割る場合でも、表示領域内に収めることを優先する。
        /// </summary>
        public static double RotatedLength(double viewportHeight)
            => Math.Max(viewportHeight - 2 * RotatedVerticalMargin, 0);

        /// <summary>
        /// 回転表示時の長さ。読み取りやすさが落ちない範囲で、バーコード以外(回転ボタンなど)も画面内に収まる長さにする。
        /// バーの太さは物理ピクセルの整数倍に切り捨てられるため、高さいっぱいまで広げても余白が増えるだけのことが多い。
        /// その分を空けるとバーが細くなり、しかも十分な太さを割る場合は、高さいっぱいまで広げる。
        /// </summary>
        /// <param name="viewportHeight">画面の表示領域の高さ(端末非依存ピクセル)</param>
        /// <param name="reservedHeight">バーコード以外に必要な高さ(端末非依存ピクセル)</param>
        /// <param name="moduleCount">余白を含むモジュール数</param>
        /// <param name="density">1端末非依存ピクセルあたりの物理ピクセル数</param>
        public static double RotatedLength(double viewportHeight, double reservedHeight, int moduleCount, double density)
        {
            var fullLength = RotatedLength(viewportHeight);
            var shorterLength = Math.Min(viewportHeight - reservedHeight, fullLength);

            // 1モジュールが1ピクセルを割る長さでは、太さが同じに見えても全体が収まらない
            var scale = density > 0 ? density : 1;
            if (shorterLength * scale < moduleCount)
                return fullLength;

            var fullModule = FitModulesToPixels(fullLength, moduleCount, density).ModuleLength;
            var shorterModule = FitModulesToPixels(shorterLength, moduleCount, density).ModuleLength;

            return shorterModule >= Math.Min(fullModule, ComfortableModuleWidth) ? shorterLength : fullLength;
        }

        /// <summary>
        /// 読み取り方向のモジュール配置を、物理ピクセルの整数倍に揃えて求める。
        /// 1モジュールが小数ピクセルのままだと、アンチエイリアスで境界がぼやけたりバー幅が不揃いになったりして
        /// 読み取れなくなるため、表示領域に収まる最大の整数ピクセルを1モジュールとし、余りは両端の余白に回す。
        /// </summary>
        /// <param name="length">読み取り方向の表示領域の長さ(端末非依存ピクセル)</param>
        /// <param name="moduleCount">余白を含むモジュール数</param>
        /// <param name="density">1端末非依存ピクセルあたりの物理ピクセル数</param>
        /// <returns>1モジュールの長さと先頭の余白(いずれも端末非依存ピクセル)</returns>
        public static (double ModuleLength, double Offset) FitModulesToPixels(double length, int moduleCount, double density)
        {
            if (moduleCount <= 0 || length <= 0)
                return (0, 0);

            var scale = density > 0 ? density : 1;
            var lengthPx = length * scale;
            var modulePx = Math.Max(1, Math.Floor(lengthPx / moduleCount));
            var offsetPx = Math.Max(0, Math.Floor((lengthPx - modulePx * moduleCount) / 2));

            return (modulePx / scale, offsetPx / scale);
        }

        /// <summary>
        /// 指定した行で黒モジュールが連続する区間(開始位置とモジュール数)を列挙する。
        /// 連続する黒モジュールを1本の矩形として描くことで、モジュール間の隙間や重なりによるバー幅のずれを防ぐ。
        /// </summary>
        public static IEnumerable<(int Start, int Length)> BlackRuns(BitMatrix matrix, int row)
        {
            var x = 0;
            while (x < matrix.Width)
            {
                if (!matrix[x, row])
                {
                    x++;
                    continue;
                }

                var start = x;
                while (x < matrix.Width && matrix[x, row])
                    x++;

                yield return (start, x - start);
            }
        }
    }
}
