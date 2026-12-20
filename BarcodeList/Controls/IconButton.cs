using Microsoft.Maui.Controls.Shapes;
using System.Windows.Input;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace BarcodeList.Controls;

/// <summary>
/// 線画アイコンだけのボタン。画像ではなく図形で描くため、ライト/ダークの色にそのまま追従する。
/// 文字が無いぶん、読み上げ用の名前をDescriptionで必ず指定すること。
/// </summary>
public class IconButton : Grid
{
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(IconButton), propertyChanged: (view, _, value) =>
            ((IconButton)view)._path.Data = Icons.Parse((string)value));

    public static readonly BindableProperty IconColorProperty = BindableProperty.Create(
        nameof(IconColor), typeof(Color), typeof(IconButton), propertyChanged: (view, _, value) =>
            ((IconButton)view)._path.Stroke = new SolidColorBrush((Color)value));

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description), typeof(string), typeof(IconButton), propertyChanged: (view, _, value) =>
            SemanticProperties.SetDescription(((IconButton)view)._tapArea, (string)value));

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command), typeof(ICommand), typeof(IconButton), propertyChanged: (view, _, value) =>
            ((IconButton)view)._tapArea.Command = (ICommand)value);

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter), typeof(object), typeof(IconButton), propertyChanged: (view, _, value) =>
            ((IconButton)view)._tapArea.CommandParameter = value);

    private readonly Path _path = new()
    {
        WidthRequest = 24,
        HeightRequest = 24,
        StrokeThickness = 1.75,
        StrokeLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    private readonly TapArea _tapArea = new();

    public IconButton()
    {
        WidthRequest = 48;
        HeightRequest = 48;
        Children.Add(_path);
        Children.Add(_tapArea);
        _tapArea.Clicked += (_, e) => Clicked?.Invoke(this, e);
    }

    public event EventHandler? Clicked;

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Color IconColor
    {
        get => (Color)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }
}
