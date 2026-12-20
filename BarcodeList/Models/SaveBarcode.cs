using BarcodeList.Resources.Strings;
using BarcodeList.Services.CreateServices;
using BarcodeList.Tool;
using SQLite;
using System;
using System.Collections.Generic;
using System.Text;
using ZXing;
using ZXing.Net.Maui;

namespace BarcodeList.Models
{

    /// <summary>
    /// バーコード情報を保存しておくためのモデルクラス
    /// BarcodeResultでも行けるか？
    /// </summary>
    public class SavedBarcode
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        /// <summary>
        /// どのフォルダに保存するかを示すためのFolderId。BarcodeFolderのIdと紐づける。nullableにしておくと、フォルダに入れないで保存することもできる。（通常の履歴）
        /// </summary>
        [Indexed(Name = "IX_SavedBarcode_FolderId_CreatedAt", Order = 1)]
        public int FolderId { get; set; }
        public string BarcodeValue { get; set; } = "";

        /// <summary>
        /// BarcodeFormatを文字列で保存する。BarcodeResultのFormatは列挙型なので、保存する際に文字列に変換して保存する。
        /// </summary>
        public string BarcodeType { get; set; } = "";

        /// <summary>
        /// スキャンされて取得したデータかどうかを示すフラグ。スキャンされたデータはIsScanned=true、手入力されたデータはIsScanned=falseとする。
        /// </summary>
        public bool IsScanned { get; set; }


        public bool IsGs1 { get; set; }

        /// <summary>
        /// ユーザーが任意で付けるバーコードの名前。付けなくてもよい(null/空文字)。
        /// </summary>
        public string? Name { get; set; }

        [Indexed(Name = "IX_SavedBarcode_FolderId_CreatedAt", Order = 2)]
        public DateTime CreatedAt { get; set; }

        /// <summary>一覧に出す日付。</summary>
        [Ignore]
        public string CreatedAtText => Common.FormatShortDate(CreatedAt, DateTime.Now);

        [Ignore]
        public ZXing.Net.Maui.BarcodeFormat BarcodeFormat => (ZXing.Net.Maui.BarcodeFormat)Enum.Parse(typeof(ZXing.Net.Maui.BarcodeFormat), BarcodeType);

        /// <summary>
        /// 一覧表示用の形式名。GS1-128は物理的にはCode128として保存されているため、
        /// BarcodeTypeをそのまま表示すると常に「Code128」と表示されてしまう。IsGs1の場合はここで補正する。
        /// </summary>
        [Ignore]
        public string DisplayTypeName => IsGs1
            ? AppResources.Format_Gs1128_Name
            : BarcodeFormatCatalog.Find(BarcodeFormat)?.DisplayName ?? BarcodeType;

        /// <summary>
        /// 一覧の1行目。名前が付いていればそれを、なければバーコードの値を表示する。
        /// </summary>
        [Ignore]
        public string DisplayTitle => HasName ? Name! : BarcodeValue;

        /// <summary>
        /// 一覧の2行目。1行目が名前なら値を、値なら形式名を表示する(形式は左の図柄でも分かるため、名前と値を優先する)。
        /// </summary>
        [Ignore]
        public string DisplaySubtitle => HasName ? BarcodeValue : DisplayTypeName;

        private bool HasName => !string.IsNullOrWhiteSpace(Name);
    }
}
