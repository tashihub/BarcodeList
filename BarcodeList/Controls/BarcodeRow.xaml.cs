using System.Windows.Input;

namespace BarcodeList.Controls;

/// <summary>
/// 履歴とフォルダの中身で共通の、バーコード1件分の行。図柄・名前(無ければ値)・日付と、操作を開く「⋮」を並べる。
/// どちらのコマンドにも、行のSavedBarcodeを渡す。
/// </summary>
public partial class BarcodeRow : ContentView
{
    public static readonly BindableProperty OpenCommandProperty = BindableProperty.Create(
        nameof(OpenCommand), typeof(ICommand), typeof(BarcodeRow));

    public static readonly BindableProperty MenuCommandProperty = BindableProperty.Create(
        nameof(MenuCommand), typeof(ICommand), typeof(BarcodeRow));

    public BarcodeRow()
    {
        InitializeComponent();
    }

    /// <summary>行を押したとき。</summary>
    public ICommand? OpenCommand
    {
        get => (ICommand?)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    /// <summary>「⋮」を押したとき。</summary>
    public ICommand? MenuCommand
    {
        get => (ICommand?)GetValue(MenuCommandProperty);
        set => SetValue(MenuCommandProperty, value);
    }
}
