using BarcodeList.ViewModels.Create;

namespace BarcodeList.Views.Create;

public partial class Gs1128CreateView : ContentPage
{

	private readonly Gs1128CreateViewModel _viewModel;
    public Gs1128CreateView(Gs1128CreateViewModel viewModel)
	{
		InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    /// <summary>AIコードを選んだら、続けて値を入力できるようにする。</summary>
    private void OnAiChipClicked(object sender, EventArgs e)
    {
        aiValueEntry.Focus();
    }

    /// <summary>
    /// 入力欄にフォーカス(ソフトキーボード表示)が残ったまま作成コマンドで画面遷移すると、
    /// 端末によってはクラッシュするため、遷移前に明示的にフォーカスを外す。
    /// フォーカスを外すだけではキーボードが残り、結果画面の下半分を隠すことがあるため、キーボードも閉じる。
    /// </summary>
    private void OnCreateClicked(object sender, EventArgs e)
    {
        _ = aiValueEntry.HideSoftInputAsync(CancellationToken.None);
        aiCodeEntry.Unfocus();
        aiValueEntry.Unfocus();
    }
}