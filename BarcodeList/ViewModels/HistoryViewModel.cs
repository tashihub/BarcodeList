using BarcodeList.Models;
using BarcodeList.Resources.Strings;
using BarcodeList.Services;
using BarcodeList.Views.Result;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace BarcodeList.ViewModels
{
    public partial class HistoryViewModel : ObservableObject
    {

        [ObservableProperty]
        public ObservableCollection<SavedBarcode> histories = new();

        private readonly DatabaseService _databaseService;
        private readonly FolderService _folderService;
        private readonly AdFrequencyService _adFrequencyService;
        private readonly InterstitialAdService _interstitialAdService;

        public HistoryViewModel(
            DatabaseService databaseService,
            FolderService folderService,
            AdFrequencyService adFrequencyService,
            InterstitialAdService interstitialAdService)
        {
            _databaseService = databaseService;
            _folderService = folderService;
            _adFrequencyService = adFrequencyService;
            _interstitialAdService = interstitialAdService;
        }

        public async Task LoadHistoriesAsync()
        {
            var histories = await _databaseService.GetBarcodesForHistoryAsync();
            Histories = new ObservableCollection<SavedBarcode>(histories);

            // 履歴タブを3回表示するごとに1回、インタースティシャル広告を表示する
            if (_adFrequencyService.ShouldShowAd("history_view", every: 3))
            {
                _interstitialAdService.LoadAndShow();
            }
        }

        /// <summary>行の「⋮」から、名前の編集と削除を選ぶ。</summary>
        [RelayCommand]
        private async Task ShowMenu(SavedBarcode barcode)
        {
            var action = await Shell.Current.DisplayActionSheetAsync(
                barcode.DisplayTitle,
                AppResources.Common_Cancel,
                null, // 削除もボタンではなく一覧に並べ、選択肢を1か所にまとめる
                AppResources.Common_RenamePromptTitle,
                AppResources.Common_Delete);

            if (action == AppResources.Common_Delete)
                await DeleteAsync(barcode);
            else if (action == AppResources.Common_RenamePromptTitle)
                await RenameAsync(barcode);
        }

        private async Task DeleteAsync(SavedBarcode barcode) 
        {
            if(barcode == null)
            {
                return;
            }


            var result = await _databaseService.DeleteHistoryAsync(barcode);
            Histories.Remove(barcode);
        }

        private async Task RenameAsync(SavedBarcode barcode)
        {
            if (barcode == null)
            {
                return;
            }

            string? newName = await Shell.Current.DisplayPromptAsync(
                AppResources.Common_RenamePromptTitle,
                AppResources.Common_RenamePromptMessage,
                AppResources.Common_OK,
                AppResources.Common_Cancel,
                initialValue: barcode.Name ?? "");

            if (newName == null)
            {
                return;
            }

            barcode.Name = string.IsNullOrWhiteSpace(newName) ? null : newName.Trim();
            await _databaseService.UpdateBarcodeAsync(barcode);

            var index = Histories.IndexOf(barcode);
            if (index >= 0)
            {
                Histories.RemoveAt(index);
                Histories.Insert(index, barcode);
            }
        }

        [RelayCommand]
        private async Task DeleteAll()
        {
            bool confirmed = await Shell.Current.DisplayAlertAsync(
                AppResources.History_DeleteAllConfirmTitle,
                AppResources.History_DeleteAllConfirmMessage,
                AppResources.Common_Delete,
                AppResources.Common_Cancel);

            if (!confirmed)
            {
                return;
            }

            var result = await _databaseService.DeleteAllHistoryAsync();
            Histories.Clear();
        }

        /// <summary>
        /// 履歴の1つをタップしたときに呼ばれるコマンド
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        private async Task OpenHistory(SavedBarcode barcode)
        {
            if (barcode == null)
            {
                return;
            }

            if (barcode.IsGs1)
            {
                // GS1バーコードの場合は、AI内訳を表示できるGS1専用の結果画面に遷移する
                await Shell.Current.GoToAsync(nameof(Gs1128ResultView),
                new Dictionary<string, object>
                {
                    ["Gs1Value"] = barcode.BarcodeValue
                });
                return;
            }

            // それ以外は共通の結果画面に遷移する
            await Shell.Current.GoToAsync(nameof(BarcodeResultView),
            new Dictionary<string, object>
            {
                ["Value"] = barcode.BarcodeValue,
                ["Format"] = barcode.BarcodeFormat
            });
        }
    }
}
