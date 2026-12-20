using Microsoft.Maui.Graphics;
using ZXing.Common;

namespace BarcodeList.Tool
{
    /// <summary>
    /// ZXing.NetのBitMatrixをGraphicsView上に自前描画するためのIDrawable。
    /// zxing:BarcodeGeneratorViewはEncodingOptions(GS1Format等)を渡せず、回転表示もできないため、
    /// GS1-128や回転表示ではこちらを使う。
    /// </summary>
    public class BitMatrixDrawable : IDrawable
    {
        public BitMatrix? Matrix { get; set; }

        /// <summary>
        /// trueの場合、90度回転して描画する(横に長すぎて画面幅に収まらないバーコードを、
        /// 画面の縦方向を使って最小バー幅を確保するため)。呼び出し側でGraphicsViewの
        /// WidthRequest/HeightRequestも縦長になるよう入れ替えて設定すること。
        /// </summary>
        public bool Rotated { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FillColor = Colors.White;
            canvas.FillRectangle(dirtyRect);

            if (Matrix == null || Matrix.Width == 0 || Matrix.Height == 0)
                return;

            // バーとスペースの幅は読み取りに直結するため、境界をぼかすアンチエイリアスを切り、
            // 1モジュールを物理ピクセルの整数倍に揃えて描く。以前はモジュール境界の隙間を埋めるために
            // 黒モジュールを1dpはみ出して描いていたが、そのぶん白スペースが潰れ、
            // 桁数の多いバーコードでは細い白スペースがほぼ消えて読み取れなくなっていた。
            canvas.Antialias = false;
            canvas.FillColor = Colors.Black;

            // 読み取り方向(BitMatrixの横方向)の長さ。回転時は画面の縦方向になる
            var length = Rotated ? dirtyRect.Height : dirtyRect.Width;
            var thickness = Rotated ? dirtyRect.Width : dirtyRect.Height;

            var density = DeviceDisplay.Current.MainDisplayInfo.Density;
            var (moduleLength, offset) = BarcodeLayout.FitModulesToPixels(length, Matrix.Width, density);
            var rowThickness = thickness / Matrix.Height;

            for (var y = 0; y < Matrix.Height; y++)
            {
                var rowStart = y * rowThickness;

                // 連続する黒モジュールは1本の矩形にまとめ、モジュール境界の隙間も重なりも作らない
                foreach (var (start, count) in BarcodeLayout.BlackRuns(Matrix, y))
                {
                    var runStart = (float)(offset + start * moduleLength);
                    var runLength = (float)(count * moduleLength);

                    if (Rotated)
                    {
                        canvas.FillRectangle(dirtyRect.X + rowStart, dirtyRect.Y + runStart, rowThickness, runLength);
                    }
                    else
                    {
                        canvas.FillRectangle(dirtyRect.X + runStart, dirtyRect.Y + rowStart, runLength, rowThickness);
                    }
                }
            }
        }
    }
}
