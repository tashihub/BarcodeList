using BarcodeList.Tool;
using BarcodeList.ViewModels.Result;
using System.ComponentModel;
using ZXing;
using ZXing.Common;

namespace BarcodeList.Views.Result;

public partial class Gs1128ResultView : ContentPage
{
	private readonly Gs1128ResultViewModel _viewModel;
    private readonly BitMatrixDrawable _drawable = new();

    /// <summary>
    /// 回転状態の初期値(自動判定)を決め終えたか。決め終える前のIsRotated変更は自動判定によるものなので、スクロールしない。
    /// </summary>
    private bool _rotationInitialized;

    public Gs1128ResultView(Gs1128ResultViewModel viewModel)
	{
		InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        gs1GraphicsView.Drawable = _drawable;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // 画面サイズ(端末の向きなど)が変わったら、表示領域に合わせてサイズを計算し直す
        SizeChanged += (_, _) => RenderBarcode();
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

        if (!_rotationInitialized && EncodeBarcode() is { } matrix)
        {
            // AIコードが増えてデータが長くなるほどバーコードのモジュール数が増え、横幅に収めようとすると
            // バー1本が細くなりすぎてスキャンできなくなる。画面の横幅に収まらない場合は、
            // 最初から90度回転して縦長に表示し、画面の縦方向を使ってバーを太くする
            // (画面内に全体が収まらないとカメラで一度に読み取れないため、スクロールでは解決できない)。
            // その後はユーザーが回転ボタンで切り替えられる。
            _viewModel.IsRotated = BarcodeLayout.NeedsRotation(matrix.Width, GetAvailableWidth());
            _rotationInitialized = true;
        }

        RenderBarcode();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Gs1128ResultViewModel.IsRotated) || !_rotationInitialized)
            return;

        RenderBarcode();

        if (_viewModel.IsRotated)
            ScrollToBarcode();
    }

    /// <summary>
    /// zxing:BarcodeGeneratorViewはGS1Formatを渡せないため、
    /// BarcodeWriterGenericで直接BitMatrixを生成する。
    /// </summary>
    private BitMatrix? EncodeBarcode()
    {
        if (string.IsNullOrEmpty(_viewModel.Gs1Value))
            return null;

        var writer = new BarcodeWriterGeneric
        {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions
            {
                GS1Format = true,
                Margin = 10,
            }
        };

        return writer.Encode(_viewModel.Gs1Value);
    }

    /// <summary>
    /// GraphicsViewにバーコードを描画する。回転時は画面の表示領域の高さいっぱいまで長さを広げてバーを太くする。
    /// </summary>
    private void RenderBarcode()
    {
        var matrix = EncodeBarcode();
        if (matrix == null)
            return;

        _drawable.Matrix = matrix;
        _drawable.Rotated = _viewModel.IsRotated;

        if (_viewModel.IsRotated)
        {
            gs1GraphicsView.WidthRequest = BarcodeLayout.BarcodeThickness;
            gs1GraphicsView.HeightRequest = BarcodeLayout.RotatedLength(matrix.Width, GetViewportHeight());
        }
        else
        {
            gs1GraphicsView.WidthRequest = BarcodeLayout.HorizontalLength(matrix.Width, GetAvailableWidth());
            gs1GraphicsView.HeightRequest = BarcodeLayout.BarcodeThickness;
        }

        gs1GraphicsView.Invalidate();
    }

    /// <summary>
    /// プレビューに使える横幅。レイアウト前でまだ幅が決まっていない場合は画面全体の幅で代用する。
    /// </summary>
    private double GetAvailableWidth()
    {
        var pageWidth = Width > 0
            ? Width
            : DeviceDisplay.Current.MainDisplayInfo.Width / DeviceDisplay.Current.MainDisplayInfo.Density;

        return pageWidth - 2 * (20 + 22); // ページPadding(20)とカードBorderPadding(22)を左右分差し引く
    }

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
        // 回転直後はGraphicsViewのサイズ変更がまだレイアウトに反映されていないため、少し待ってからスクロールする
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), async () =>
        {
            try
            {
                await pageScrollView.ScrollToAsync(gs1GraphicsView, ScrollToPosition.Center, true);
            }
            catch (Exception ex)
            {
                AppLogger.LogError("Gs1128ResultView.ScrollToBarcode failed", ex);
            }
        });
    }
}
