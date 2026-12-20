using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using BarcodeList.ViewModels.Result;
using System.ComponentModel;
using ZXing;
using ZXing.Common;

namespace BarcodeList.Views.Result;

public partial class BarcodeResultView : ContentPage
{
    private readonly BarcodeResultViewModel _viewModel;
    private readonly BitMatrixDrawable _rotatedDrawable = new() { Rotated = true };

    public BarcodeResultView(BarcodeResultViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        rotatedGraphicsView.Drawable = _rotatedDrawable;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // 画面サイズ(端末の向きなど)が変わったら、回転表示の長さを表示領域の高さに合わせ直す
        SizeChanged += (_, _) =>
        {
            if (_viewModel.IsRotated)
                RenderRotatedBarcode();
        };
    }

    private bool _isInitialized = false;
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_isInitialized)
        {
            await _viewModel.InitializeAsync();
            _isInitialized = true;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(BarcodeResultViewModel.IsRotated) || !_viewModel.IsRotated)
            return;

        if (RenderRotatedBarcode())
            ScrollToBarcode();
    }

    /// <summary>
    /// zxing:BarcodeGeneratorViewは回転表示できないため、回転時はBitMatrixを直接生成して
    /// GraphicsViewに縦向きで描画する。長さは画面の表示領域の高さいっぱいまで広げてバーを太くする。
    /// </summary>
    /// <returns>描画できた場合true</returns>
    private bool RenderRotatedBarcode()
    {
        try
        {
            var writer = new BarcodeWriterGeneric
            {
                Format = BarcodeFormatCatalog.ToZXingFormat(_viewModel.Format),
                Options = new EncodingOptions { Margin = 10 }
            };

            var matrix = writer.Encode(_viewModel.BarcodeValue);
            _rotatedDrawable.Matrix = matrix;

            rotatedGraphicsView.WidthRequest = BarcodeLayout.BarcodeThickness;
            rotatedGraphicsView.HeightRequest = BarcodeLayout.RotatedLength(
                GetViewportHeight(), GetReservedHeight(), matrix.Width, DeviceDisplay.Current.MainDisplayInfo.Density);
            rotatedGraphicsView.Invalidate();
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("BarcodeResultView.RenderRotatedBarcode failed", ex);
            _viewModel.IsRotated = false;
            return false;
        }
    }

    /// <summary>
    /// 回転表示のとき、バーコードの下の値と回転ボタンまで画面内に見せるために空けておく高さ。
    /// </summary>
    private double GetReservedHeight()
        => 2 * pageStack.Padding.Top + 2 * 3 /* 枠線とその内側の余白 */ + pageStack.Spacing + valueLabel.Height + pageStack.Spacing + Math.Max(rotateButton.Height, rotateButton.MinimumHeightRequest);

    /// <summary>
    /// 画面の表示領域の高さ。レイアウト前でまだ高さが決まっていない場合は画面全体の高さで代用する。
    /// </summary>
    private double GetViewportHeight()
    {
        if (Height > 0)
            return Height;

        var display = DeviceDisplay.Current.MainDisplayInfo;
        return display.Height / display.Density;
    }

    /// <summary>
    /// 回転したバーコード全体が画面内に収まるよう、バーコードが画面中央に来る位置までスクロールする。
    /// </summary>
    private void ScrollToBarcode()
    {
        // 回転直後はGraphicsViewのサイズ変更・表示切替がまだレイアウトに反映されていないため、少し待ってからスクロールする
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), async () =>
        {
            try
            {
                await pageScrollView.ScrollToAsync(rotatedGraphicsView, ScrollToPosition.Center, true);
            }
            catch (Exception ex)
            {
                AppLogger.LogError("BarcodeResultView.ScrollToBarcode failed", ex);
            }
        });
    }
}
