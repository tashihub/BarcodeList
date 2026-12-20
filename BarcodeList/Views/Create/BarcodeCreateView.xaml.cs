using BarcodeList.ViewModels.Create;

namespace BarcodeList.Views.Create;

public partial class BarcodeCreateView : ContentPage
{
    private readonly BarcodeCreateViewModel _viewModel;
    public BarcodeCreateView(BarcodeCreateViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    /// <summary>
    /// 入力欄にフォーカス(ソフトキーボード表示)が残ったまま作成コマンドで画面遷移すると、
    /// 端末によってはクラッシュするため、遷移前に明示的にフォーカスを外す。
    /// フォーカスを外すだけではキーボードが残り、結果画面の下半分を隠すことがあるため、キーボードも閉じる。
    /// </summary>
    private void OnCreateClicked(object sender, EventArgs e)
    {
        _ = valueEntry.HideSoftInputAsync(CancellationToken.None);
        valueEntry.Unfocus();
    }
}
