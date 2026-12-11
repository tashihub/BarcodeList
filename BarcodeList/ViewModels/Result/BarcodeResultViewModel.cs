using BarcodeList.Models;
using BarcodeList.Resources.Strings;
using BarcodeList.Services;
using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ZXing.Net.Maui;

namespace BarcodeList.ViewModels.Result;

/// <summary>
/// QR/Code39/Code128/EAN13/EAN8/UPC-A/ITF/Codabar/Code93/DataMatrix/PDF417/Aztec共通の結果画面。
/// GS1-128はAI内訳表示が必要なため、Gs1128ResultViewModelを別途使う。
/// </summary>
public partial class BarcodeResultViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty]
    private string barcodeValue = "";

    [ObservableProperty]
    private BarcodeFormat format;

    [ObservableProperty]
    private BarcodeFolder? selectedFolder;

    /// <summary>
    /// ユーザーが任意で入力するバーコードの名前。空でもよい。
    /// </summary>
    [ObservableProperty]
    private string name = "";

    [ObservableProperty]
    private ObservableCollection<BarcodeFolder> folders = new();

    public string DisplayName => BarcodeFormatCatalog.Find(Format)?.DisplayName ?? Format.ToString();

    public bool IsWebUrl => Common.IsWebUrl(BarcodeValue);

    /// <summary>
    /// QR/Data Matrix/Aztecのような正方形系の2Dバーコードかどうか。
    /// これらは横長のプレビュー枠だと見切れてしまうため、プレビューを正方形にするかの判定に使う。
    /// </summary>
    public bool IsMatrixFormat => Format is BarcodeFormat.QrCode or BarcodeFormat.DataMatrix or BarcodeFormat.Aztec;

    /// <summary>
    /// EAN-13/EAN-8/UPC-Aのような桁数固定の1次元バーコードかどうか。
    /// 桁数が短く固定なのでプレビュー枠の余白を減らして表示幅を広げ、読み取りやすくする。
    /// </summary>
    public bool IsFixedLengthFormat => Format is BarcodeFormat.Ean13 or BarcodeFormat.Ean8 or BarcodeFormat.UpcA;

    /// <summary>
    /// プレビューを90度回転して縦向きに表示しているか。
    /// 桁数の多いバーコードは横幅に収めるとバーが細くなり読み取れないことがあるため、
    /// 縦向きにして画面の高さを使い、バーを太く表示できるようにする。
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RotateButtonText))]
    private bool isRotated;

    /// <summary>
    /// 回転ボタンを表示するか(回転して表示幅が広がる1次元バーコードのみ)。
    /// </summary>
    public bool CanRotate => BarcodeLayout.CanRotate(Format);

    public string RotateButtonText => IsRotated ? AppResources.Result_RotateBackButton : AppResources.Result_RotateButton;

    private readonly FolderService _folderService;
    private readonly AdFrequencyService _adFrequencyService;
    private readonly InterstitialAdService _interstitialAdService;

    public BarcodeResultViewModel(
        FolderService folderService,
        AdFrequencyService adFrequencyService,
        InterstitialAdService interstitialAdService)
    {
        _folderService = folderService;
        _adFrequencyService = adFrequencyService;
        _interstitialAdService = interstitialAdService;
    }

    partial void OnBarcodeValueChanged(string value)
    {
        OnPropertyChanged(nameof(IsWebUrl));
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Value", out var valueObj))
        {
            BarcodeValue = valueObj?.ToString() ?? "";
        }

        if (query.TryGetValue("Format", out var formatObj) && formatObj is BarcodeFormat formatValue)
        {
            Format = formatValue;
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(IsMatrixFormat));
            OnPropertyChanged(nameof(IsFixedLengthFormat));
            OnPropertyChanged(nameof(CanRotate));
        }
    }

    [RelayCommand]
    private void ToggleRotation()
    {
        IsRotated = !IsRotated;
    }

    [RelayCommand]
    private async Task OpenWebUrl()
    {
        if (!IsWebUrl)
            return;

        await Launcher.OpenAsync(BarcodeValue);
    }

    /// <summary>
    /// 初期化処理。フォルダ一覧を取得してViewModelに設定する
    /// </summary>
    internal async Task InitializeAsync()
    {
        try
        {
            Folders = await _folderService.LoadFoldersAsync();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("BarcodeResultViewModel.InitializeAsync failed", ex);
        }
    }

    [RelayCommand]
    private async Task CreateFolder()
    {
        var newFolder = await _folderService.CreateFolderAsync();
        if (newFolder == null)
        {
            Console.WriteLine("フォルダの作成がキャンセルされました。");
            return;
        }
        Folders.Add(newFolder);
        SelectedFolder = newFolder;
    }

    [RelayCommand]
    private async Task Save()
    {
        if (SelectedFolder == null)
        {
            await Shell.Current.DisplayAlertAsync(AppResources.Common_FolderNotSelectedTitle, AppResources.Common_FolderNotSelectedMessage, AppResources.Common_OK);
            return;
        }

        bool success = await _folderService.SaveToFolderAsync(BarcodeValue, Format, SelectedFolder, name: Name);
        if (success)
        {
            await Shell.Current.DisplayAlertAsync(AppResources.Common_SaveSuccessTitle, string.Format(AppResources.Common_SaveSuccessMessage, SelectedFolder.Name), AppResources.Common_OK);

            // バーコードを3回保存するごとに1回、インタースティシャル広告を表示する
            if (_adFrequencyService.ShouldShowAd("barcode_saved", every: 3))
            {
                _interstitialAdService.LoadAndShow();
            }
        }
        else
        {
            await Shell.Current.DisplayAlertAsync(AppResources.Common_SaveFailureTitle, AppResources.Common_SaveFailureMessage, AppResources.Common_OK);
            AppLogger.LogWarning("BarcodeResultViewModel.Save: SaveToFolderAsync returned false");
        }
    }
}
