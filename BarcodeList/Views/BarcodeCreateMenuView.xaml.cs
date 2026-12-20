using BarcodeList.ViewModels;

namespace BarcodeList.Views;

public partial class BarcodeCreateMenuView : ContentPage
{
	private readonly BarcodeCreateMenuViewModel _viewModel;
    public BarcodeCreateMenuView(BarcodeCreateMenuViewModel viewModel)
	{
		InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        // レイアウト中に高さを変えてもAndroidでは反映されないため、レイアウトが終わってから変える
        pageScrollView.SizeChanged += (_, _) => Dispatcher.Dispatch(FitRowsToScreen);
    }

    /// <summary>
    /// 小さい画面でもスクロールせずに全形式を選べるよう、1次元バーコードの3行を画面の残りの高さに収める。
    /// それでも収まらないほど低い画面では、図柄が潰れない高さで止めてスクロールさせる。
    /// </summary>
    private void FitRowsToScreen()
    {
        const double minHeight = 304; // 1行96
        const double maxHeight = 388; // 1行124

        var remaining = pageScrollView.Height
            - pageStack.Padding.VerticalThickness - matrixGrid.Height - pageStack.Spacing;
        linearGrid.HeightRequest = Math.Clamp(remaining, minHeight, maxHeight);
    }
}