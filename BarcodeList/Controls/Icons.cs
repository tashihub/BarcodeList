using Microsoft.Maui.Controls.Shapes;

namespace BarcodeList.Controls;

/// <summary>24×24のマス目で描いた線画アイコンのパス。線の太さは使う側で1.75に揃える。</summary>
public static class Icons
{
    public const string Plus = "M12,5 L12,19 M5,12 L19,12";
    public const string Close = "M7,7 L17,17 M17,7 L7,17";
    public const string Trash = "M4,7 L20,7 M9,7 L9,4 L15,4 L15,7 M6,7 L7,20 L17,20 L18,7 M10,11 L10,16 M14,11 L14,16";
    public const string More = "M12,4.5 A0.9,0.9 0 1 1 11.99,4.5 Z M12,11.1 A0.9,0.9 0 1 1 11.99,11.1 Z M12,17.7 A0.9,0.9 0 1 1 11.99,17.7 Z";
    public const string Torch = "M8,3 L16,3 L16,7 L14,10 L14,21 L10,21 L10,10 L8,7 Z M12,13 L12,15";

    // XAMLのPath.Dataにはx:Staticで文字列を渡せないため、そこで使うものは図形として公開する
    public static Geometry PlusGeometry => Parse(Plus);
    public static Geometry ChevronRightGeometry => Parse("M9,6 L15,12 L9,18");
    public static Geometry ChevronDownGeometry => Parse("M6,9 L12,15 L18,9");

    public static Geometry Parse(string path) => (Geometry)new PathGeometryConverter().ConvertFromInvariantString(path)!;
}
