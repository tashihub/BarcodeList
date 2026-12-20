using BarcodeList.Tool;
using ZXing.Common;
using ZXing.Net.Maui;

namespace BarcodeList.Controls;

/// <summary>
/// 値と形式から本物のバーコードの縮小図柄を描く。作成メニュー・一覧・入力中の確認表示で、
/// 形式の説明やアイコンの代わりに使う。読み取り用の表示は結果画面が担当する。
/// </summary>
public class SymbolView : GraphicsView, IDrawable
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(string), typeof(SymbolView), propertyChanged: OnSymbolChanged);

    public static readonly BindableProperty FormatProperty = BindableProperty.Create(
        nameof(Format), typeof(BarcodeFormat), typeof(SymbolView), BarcodeFormat.QrCode, propertyChanged: OnSymbolChanged);

    public static readonly BindableProperty IsGs1Property = BindableProperty.Create(
        nameof(IsGs1), typeof(bool), typeof(SymbolView), false, propertyChanged: OnSymbolChanged);

    public static readonly BindableProperty InkColorProperty = BindableProperty.Create(
        nameof(InkColor), typeof(Color), typeof(SymbolView), Colors.Black,
        propertyChanged: (view, _, _) => ((SymbolView)view).Invalidate());

    private BitMatrix? _matrix;
    private bool _needsEncode = true;

    public SymbolView()
    {
        Drawable = this;

        // 行やメニュー項目のタップを、上に重なる図柄が横取りしないようにする
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public BarcodeFormat Format
    {
        get => (BarcodeFormat)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    public bool IsGs1
    {
        get => (bool)GetValue(IsGs1Property);
        set => SetValue(IsGs1Property, value);
    }

    public Color InkColor
    {
        get => (Color)GetValue(InkColorProperty);
        set => SetValue(InkColorProperty, value);
    }

    private static void OnSymbolChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (SymbolView)bindable;
        view._needsEncode = true;
        view.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        // Value・Format・IsGs1は別々に届くため、揃ったあとの描画時に1回だけエンコードする
        if (_needsEncode)
        {
            _matrix = SymbolThumbnail.Encode(Value, Format, IsGs1);
            _needsEncode = false;
        }

        if (_matrix == null)
            return;

        var density = DeviceDisplay.Current.MainDisplayInfo.Density;
        if (density <= 0)
            density = 1;

        var keepAspect = !IsGs1 && Format is BarcodeFormat.QrCode or BarcodeFormat.DataMatrix or BarcodeFormat.Aztec;
        var bars = SymbolThumbnail.Layout(
            _matrix,
            dirtyRect.Width * density,
            dirtyRect.Height * density,
            minModuleLength: Math.Max(1, density * 0.6),
            keepAspect);

        canvas.Antialias = false;
        canvas.FillColor = InkColor;
        foreach (var bar in bars)
        {
            canvas.FillRectangle(
                (float)(dirtyRect.X + bar.X / density),
                (float)(dirtyRect.Y + bar.Y / density),
                (float)(bar.Width / density),
                (float)(bar.Height / density));
        }
    }
}
