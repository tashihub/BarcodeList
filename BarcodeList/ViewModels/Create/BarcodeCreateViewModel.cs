using BarcodeList.Models;
using BarcodeList.Resources.Strings;
using BarcodeList.Services;
using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using BarcodeList.Views.Result;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui;
using System;
using System.Collections.Generic;
using ZXing.Common;
using ZXing.Net.Maui;

namespace BarcodeList.ViewModels.Create;

/// <summary>
/// 単一値を入力するだけで作成できる全フォーマット(QR/Code39/Code128/EAN13/EAN8/UPC-A/ITF/Codabar/Code93/DataMatrix/PDF417/Aztec)
/// 共通の作成画面。作成メニューから必ずフォーマットを指定して遷移してくる。
/// GS1-128は複数AI要素の入力が必要なため、Gs1128CreateViewModelを別途使う。
/// </summary>
public partial class BarcodeCreateViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Placeholder))]
    [NotifyPropertyChangedFor(nameof(FormatHint))]
    [NotifyPropertyChangedFor(nameof(Keyboard))]
    [NotifyPropertyChangedFor(nameof(EntryMaxLength))]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(IsMatrixFormat))]
    [NotifyPropertyChangedFor(nameof(PreviewValue))]
    [NotifyPropertyChangedFor(nameof(IsPreviewSample))]
    private BarcodeFormatDefinition selectedFormat;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewValue))]
    [NotifyPropertyChangedFor(nameof(IsPreviewSample))]
    private string inputValue = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string errorMessage = "";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string Placeholder => SelectedFormat?.Placeholder ?? "";
    public string FormatHint => SelectedFormat?.FormatHint ?? "";
    public Keyboard Keyboard => SelectedFormat?.NumericKeyboard == true ? Keyboard.Numeric : Keyboard.Default;
    public int EntryMaxLength => SelectedFormat?.MaxLength > 0 ? SelectedFormat.MaxLength : int.MaxValue;
    public string Title => SelectedFormat?.DisplayName ?? "";
    public bool IsMatrixFormat => SelectedFormat?.Format is BarcodeFormat.QrCode or BarcodeFormat.DataMatrix or BarcodeFormat.Aztec;

    /// <summary>入力欄の上に図柄で見せる値。作成できる値になるまでは見本を見せる。</summary>
    public string PreviewValue => ValidInputOrNull() ?? SelectedFormat?.SampleValue ?? "";

    /// <summary>PreviewValueが見本(まだ作成できる値が入力されていない)かどうか。見本は薄く表示する。</summary>
    public bool IsPreviewSample => ValidInputOrNull() == null;

    private readonly DatabaseService _databaseService;
    private readonly AdFrequencyService _adFrequencyService;
    private readonly InterstitialAdService _interstitialAdService;

    public BarcodeCreateViewModel(
        DatabaseService databaseService,
        AdFrequencyService adFrequencyService,
        InterstitialAdService interstitialAdService)
    {
        _databaseService = databaseService;
        _adFrequencyService = adFrequencyService;
        _interstitialAdService = interstitialAdService;
        selectedFormat = BarcodeFormatCatalog.All[0];
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Format", out var formatObj) && formatObj is BarcodeFormat format)
        {
            var definition = BarcodeFormatCatalog.Find(format);
            if (definition != null)
            {
                SelectedFormat = definition;
            }
        }

        InputValue = "";
        ErrorMessage = "";
    }

    /// <summary>今の入力で作成されるバーコードの値。まだ作成できない入力の場合はnull。</summary>
    private string? ValidInputOrNull()
    {
        if (SelectedFormat == null || string.IsNullOrWhiteSpace(InputValue))
            return null;

        var normalized = SelectedFormat.Normalize(InputValue);
        if (!string.IsNullOrEmpty(SelectedFormat.Validate(normalized)))
            return null;

        return SelectedFormat.AppendCheckDigit?.Invoke(normalized) ?? normalized;
    }

    partial void OnSelectedFormatChanged(BarcodeFormatDefinition value)
    {
        ErrorMessage = "";
    }

    [RelayCommand]
    private async Task Create()
    {
        if (SelectedFormat == null)
        {
            ErrorMessage = AppResources.Create_SelectFormatError;
            return;
        }

        if (string.IsNullOrWhiteSpace(InputValue))
        {
            ErrorMessage = AppResources.Create_EnterValueError;
            return;
        }

        var normalized = SelectedFormat.Normalize(InputValue);

        var validationError = SelectedFormat.Validate(normalized);
        if (!string.IsNullOrEmpty(validationError))
        {
            ErrorMessage = validationError;
            return;
        }

        var finalValue = SelectedFormat.AppendCheckDigit != null
            ? SelectedFormat.AppendCheckDigit(normalized)
            : normalized;

        // 実際にバーコードとしてエンコードできるかをここで確認してから履歴に保存する。
        // 先に保存してしまうと、結果画面でのエンコード時にクラッシュした場合、
        // 同じ壊れたデータが履歴に残り、履歴から開こうとするたびに再クラッシュしてしまうため。
        try
        {
            var writer = new global::ZXing.BarcodeWriterGeneric
            {
                Format = BarcodeFormatCatalog.ToZXingFormat(SelectedFormat.Format),
                Options = new EncodingOptions { Margin = 10 }
            };
            writer.Encode(finalValue);
        }
        catch (Exception ex)
        {
            ErrorMessage = AppResources.Create_EncodeError;
            AppLogger.LogError("BarcodeCreateViewModel.Create: encode check failed", ex);
            return;
        }

        var savedBarcode = new SavedBarcode
        {
            BarcodeValue = finalValue,
            BarcodeType = SelectedFormat.Format.ToString(),
            FolderId = 0,
            CreatedAt = DateTime.Now,
        };
        await _databaseService.SaveBarcodeAsync(savedBarcode);

        InputValue = "";
        ErrorMessage = "";

        // バーコードを3回作成するごとに1回、インタースティシャル広告を表示する
        var shouldShowAd = _adFrequencyService.ShouldShowAd("barcode_created", every: 3);

        await Shell.Current.GoToAsync(
            nameof(BarcodeResultView),
            new Dictionary<string, object>
            {
                ["Value"] = finalValue,
                ["Format"] = SelectedFormat.Format
            });

        // 結果画面への遷移が完了してから広告を表示する(遷移中に表示すると画面遷移と広告表示が競合してクラッシュするため)
        if (shouldShowAd)
        {
            _interstitialAdService.LoadAndShow();
        }
    }
}
