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
        /// カメラで一度に全体を写せるよう上下に余白を残すが、それでも最小バー幅を割る場合は最小バー幅を優先する。
        /// </summary>
        public static double RotatedLength(int moduleCount, double viewportHeight)
            => Math.Max(viewportHeight - 2 * RotatedVerticalMargin, moduleCount * MinModuleWidth);
    }
}
