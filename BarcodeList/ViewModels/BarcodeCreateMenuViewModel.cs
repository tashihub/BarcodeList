using BarcodeList.Resources.Strings;
using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using BarcodeList.Views.Create;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using ZXing.Net.Maui;

namespace BarcodeList.ViewModels
{
    /// <summary>作成メニューの1マス。SampleValueを図柄にして形式の見た目を示す。</summary>
    public record CreateMenuItem(string Name, BarcodeFormat Format, bool IsGs1, string SampleValue, int Row, int Column);

    /// <summary>
    /// 作成メニュー。項目はBarcodeFormatCatalogから作るため、エントリを足すとメニューにも反映される
    /// (行や列が増える場合は、BarcodeCreateMenuView側の行・列の定義も増やすこと)。
    /// </summary>
    public partial class BarcodeCreateMenuViewModel : ObservableObject
    {
        private const int MatrixColumns = 2;
        private const int LinearColumns = 3;
        private const string Gs1SampleValue = "0104912345678904";

        /// <summary>2次元コード。よく使うQRコードを先頭に、2列で並べる。</summary>
        public IReadOnlyList<CreateMenuItem> MatrixItems { get; } = BarcodeFormatCatalog.All
            .Where(f => !BarcodeLayout.CanRotate(f.Format))
            .OrderBy(f => f.Format == BarcodeFormat.Pdf417)
            .Select((f, i) => new CreateMenuItem(f.DisplayName, f.Format, false, f.SampleValue, i / MatrixColumns, i % MatrixColumns))
            .ToList();

        /// <summary>1次元バーコード。GS1-128は専用画面で作るためカタログに無く、先頭に足す。</summary>
        public IReadOnlyList<CreateMenuItem> LinearItems { get; } = BarcodeFormatCatalog.All
            .Where(f => BarcodeLayout.CanRotate(f.Format))
            .Select(f => (Name: f.DisplayName, f.Format, IsGs1: false, f.SampleValue))
            .Prepend((Name: AppResources.Format_Gs1128_Name, Format: BarcodeFormat.Code128, IsGs1: true, SampleValue: Gs1SampleValue))
            .Select((f, i) => new CreateMenuItem(f.Name, f.Format, f.IsGs1, f.SampleValue, i / LinearColumns, i % LinearColumns))
            .ToList();

        [RelayCommand]
        private async Task Open(CreateMenuItem item)
        {
            if (item == null)
                return;

            if (item.IsGs1)
            {
                await Shell.Current.GoToAsync(nameof(Gs1128CreateView));
                return;
            }

            await Shell.Current.GoToAsync(nameof(BarcodeCreateView),
                new Dictionary<string, object>
                {
                    ["Format"] = item.Format
                });
        }
    }
}
