namespace BarcodeList.Controls;

/// <summary>
/// 親レイアウト全体を覆う透明なボタン。押している間だけ、同じ親の中身を薄くして反応を返す。
/// TapGestureRecognizerと違い、読み上げ機能にもボタンとして伝わる。
/// </summary>
public class TapArea : Button
{
    public TapArea()
    {
        BackgroundColor = Colors.Transparent;
        Pressed += (_, _) => SetSiblingOpacity(0.35);
        Released += (_, _) => SetSiblingOpacity(1);
    }

    private void SetSiblingOpacity(double opacity)
    {
        if (Parent is not Layout layout)
            return;

        foreach (var sibling in layout.Children.OfType<VisualElement>().Where(child => child != this))
            sibling.Opacity = opacity;
    }
}
