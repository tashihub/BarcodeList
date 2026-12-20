using BarcodeList.Resources.Strings;
using BarcodeList.Services;
using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using BarcodeList.Views.Result;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui;
using System;
using System.Collections.ObjectModel;
using ZXing;
using ZXing.Common;

namespace BarcodeList.ViewModels.Create;

/// <summary>GS1-128作成画面で、押すとAIコードが入るボタン1つ分。</summary>
public partial class AiChip(string ai, string name) : ObservableObject
{
    public string Ai { get; } = ai;
    public string Name { get; } = name;

    [ObservableProperty]
    private bool isSelected;
}

public partial class Gs1128CreateViewModel : ObservableObject
{
    [ObservableProperty]
    private string newAiCode = "";

    [ObservableProperty]
    private string newAiValue = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string errorMessage = "";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public ObservableCollection<Gs1Element> Elements { get; } = new();

    public bool HasElements => Elements.Count > 0;

    /// <summary>
    /// 名前で選べるAIコード。ここにないAIコードも直接入力すれば作成できるが、
    /// このアプリでの再読み込み時の内訳表示は保証されない。
    /// </summary>
    public IReadOnlyList<AiChip> AiChips { get; } =
        Gs1AiTable.GetReferenceList().Select(item => new AiChip(item.Ai, item.Name)).ToList();

    /// <summary>
    /// 入力中のAIコードが既知AIかどうかをリアルタイムで表示するためのヒント文言(名前+入力形式)。
    /// </summary>
    public string NewAiNameHint
    {
        get
        {
            if (string.IsNullOrWhiteSpace(NewAiCode))
                return "";

            var name = Gs1AiTable.GetAiName(NewAiCode);
            var formatHint = Gs1AiTable.GetFormatHint(NewAiCode);
            return string.IsNullOrEmpty(formatHint) ? name : $"{name}  {formatHint}";
        }
    }

    /// <summary>既知AIが数字のみの場合は数字キーボードを表示する。</summary>
    public Keyboard NewAiValueKeyboard => Gs1AiTable.IsNumericOnly(NewAiCode) ? Keyboard.Numeric : Keyboard.Default;

    /// <summary>既知AIの桁数に応じた入力欄のMaxLength(0以下は無制限)。</summary>
    public int NewAiValueMaxLength
    {
        get
        {
            var maxLength = Gs1AiTable.GetMaxLength(NewAiCode);
            return maxLength > 0 ? maxLength : int.MaxValue;
        }
    }

    private readonly Gs1128CreateService _gs1128Service;
    private readonly AdFrequencyService _adFrequencyService;
    private readonly InterstitialAdService _interstitialAdService;

    public Gs1128CreateViewModel(
        Gs1128CreateService gs1128Service,
        AdFrequencyService adFrequencyService,
        InterstitialAdService interstitialAdService)
    {
        _gs1128Service = gs1128Service;
        _adFrequencyService = adFrequencyService;
        _interstitialAdService = interstitialAdService;
        Elements.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasElements));
    }

    partial void OnNewAiCodeChanged(string value)
    {
        foreach (var chip in AiChips)
            chip.IsSelected = chip.Ai == value;

        OnPropertyChanged(nameof(NewAiNameHint));
        OnPropertyChanged(nameof(NewAiValueKeyboard));
        OnPropertyChanged(nameof(NewAiValueMaxLength));
    }

    [RelayCommand]
    private void SelectAi(AiChip chip)
    {
        NewAiCode = chip.Ai;
        ErrorMessage = "";
    }

    [RelayCommand]
    private void AddElement()
    {
        var aiError = _gs1128Service.ValidateAiCode(NewAiCode);
        if (!string.IsNullOrEmpty(aiError))
        {
            ErrorMessage = aiError;
            return;
        }

        var valueError = _gs1128Service.ValidateValue(NewAiCode, NewAiValue);
        if (!string.IsNullOrEmpty(valueError))
        {
            ErrorMessage = valueError;
            return;
        }

        Elements.Add(new Gs1Element
        {
            Ai = NewAiCode,
            Name = Gs1AiTable.GetAiName(NewAiCode),
            Value = NewAiValue
        });

        NewAiCode = "";
        NewAiValue = "";
        ErrorMessage = "";
    }

    [RelayCommand]
    private void RemoveElement(Gs1Element element)
    {
        if (element == null)
            return;

        Elements.Remove(element);
    }

    [RelayCommand]
    private async Task Create()
    {
        if (Elements.Count == 0)
        {
            ErrorMessage = AppResources.Gs1Create_NoElementsError;
            return;
        }

        var gs1Value = Gs1128CreateService.BuildGs1Value(Elements);

        // 実際にバーコードとしてエンコードできるかをここで確認してから履歴に保存する。
        // 先に保存してしまうと、結果画面でのエンコード時にクラッシュした場合、
        // 同じ壊れたデータが履歴に残り、履歴から開こうとするたびに再クラッシュしてしまうため。
        try
        {
            var writer = new BarcodeWriterGeneric
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions { GS1Format = true, Margin = 10 }
            };
            writer.Encode(gs1Value);
        }
        catch (Exception ex)
        {
            ErrorMessage = AppResources.Create_EncodeError;
            AppLogger.LogError("Gs1128CreateViewModel.Create: encode check failed", ex);
            return;
        }

        await _gs1128Service.SaveBarcodeToHistory(gs1Value, 0);

        // バーコードを3回作成するごとに1回、インタースティシャル広告を表示する
        var shouldShowAd = _adFrequencyService.ShouldShowAd("barcode_created", every: 3);

        await Shell.Current.GoToAsync(
            nameof(Gs1128ResultView),
            new Dictionary<string, object>
            {
                ["Gs1Value"] = gs1Value
            });

        // 結果画面への遷移が完了してから広告を表示する(遷移中に表示すると画面遷移と広告表示が競合してクラッシュするため)
        if (shouldShowAd)
        {
            _interstitialAdService.LoadAndShow();
        }
    }
}
