using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using SchoolDesk.Models;

namespace SchoolDesk.Services;

public sealed class AppearanceService(string? filePath = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static AppearancePreferences _current = new();
    private static bool _nativeBackdropAvailable;
    private readonly string _filePath = filePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SchoolDesk",
        "appearance.json");

    public static AppearancePreferences Current => _current;

    public static void SetNativeBackdropAvailable(bool available)
    {
        _nativeBackdropAvailable = available;
        Apply(_current);
    }

    public AppearancePreferences Load()
    {
        if (!File.Exists(_filePath))
            return new AppearancePreferences();

        var preferences = JsonSerializer.Deserialize<AppearancePreferences>(File.ReadAllText(_filePath))
            ?? throw new InvalidDataException("Les préférences d’apparence sont vides.");
        if (preferences.Theme is not ("Dark" or "Light") ||
            preferences.Accent is not ("Violet" or "Blue" or "Mint" or "Rose"))
            throw new InvalidDataException("Les préférences de thème ou de couleur sont inconnues.");
        _current = preferences;
        return preferences;
    }

    public void Save(AppearancePreferences preferences)
    {
        if (preferences.Theme is not ("Dark" or "Light") ||
            preferences.Accent is not ("Violet" or "Blue" or "Mint" or "Rose"))
            throw new InvalidDataException("Choisis un thème et une couleur d’accent valides.");

        var directory = Path.GetDirectoryName(Path.GetFullPath(_filePath))!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _filePath + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(preferences, JsonOptions));
            if (File.Exists(_filePath) && !File.Exists(_filePath + ".bak"))
                File.Copy(_filePath, _filePath + ".bak");
            File.Move(temporaryPath, _filePath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public static void Apply(AppearancePreferences preferences)
    {
        _current = new AppearancePreferences { Theme = preferences.Theme, Accent = preferences.Accent };
        var resources = Application.Current.Resources;
        var dark = preferences.Theme == "Dark";
        if (Application.Current.MainWindow is { IsInitialized: true } window &&
            new WindowInteropHelper(window).Handle != IntPtr.Zero)
            _nativeBackdropAvailable = WindowBackdropService.TryApply(window, dark);
        var accent = preferences.Accent switch
        {
            "Blue" => dark ? Color.FromRgb(10, 132, 255) : Color.FromRgb(0, 122, 255),
            "Mint" => dark ? Color.FromRgb(48, 209, 88) : Color.FromRgb(36, 138, 61),
            "Rose" => dark ? Color.FromRgb(255, 105, 97) : Color.FromRgb(215, 0, 21),
            _ => dark ? Color.FromRgb(191, 170, 255) : Color.FromRgb(106, 64, 190)
        };
        SetColor(resources, "WindowBrush", _nativeBackdropAvailable
            ? dark ? "#A61C1C1E" : "#BDF2F2F7"
            : dark ? "#FF1C1C1E" : "#FFF2F2F7");
        SetColor(resources, "NavigationGlassBrush", _nativeBackdropAvailable
            ? dark ? "#881C1C1E" : "#D0F2F2F7"
            : dark ? "#FF1C1C1E" : "#FFF2F2F7");
        SetColor(resources, "SurfaceBrush", _nativeBackdropAvailable
            ? dark ? "#D2222225" : "#E0FDFDFF"
            : dark ? "#FF222225" : "#FFFDFDFF");
        SetColor(resources, "SubtleSurfaceBrush", _nativeBackdropAvailable
            ? dark ? "#C92C2C30" : "#D6F2F2F7"
            : dark ? "#FF2C2C30" : "#FFF2F2F7");
        SetColor(resources, "ElevatedSurfaceBrush", _nativeBackdropAvailable
            ? dark ? "#E138383D" : "#EBFFFFFF"
            : dark ? "#FF38383D" : "#FFFFFFFF");
        SetColor(resources, "GlassSurfaceBrush", dark ? "#8F36363C" : "#BFFFFFFF");
        SetColor(resources, "HoverSurfaceBrush", dark ? "#FF3A3A3F" : "#FFE4E4E9");
        SetColor(resources, "ScrollThumbBrush", dark ? "#FF626266" : "#FFAEAEB2");
        SetColor(resources, "ScrollThumbHoverBrush", dark ? "#FF86868B" : "#FF636366");
        SetColor(resources, "GlassInnerHighlightBrush", dark ? "#55FFFFFF" : "#A0FFFFFF");
        SetColor(resources, "GlassTopHighlightBrush", dark ? "#78FFFFFF" : "#FFFFFFFF");
        SetColor(resources, "TextBrush", dark ? "#FFF5F5F7" : "#FF1C1C1E");
        SetColor(resources, "MutedBrush", dark ? "#FFB3B3B8" : "#FF636366");
        SetColor(resources, "BorderBrush", dark ? "#553A3A3C" : "#70C6C6C8");
        SetColor(resources, "BorderStrongBrush", dark ? "#FF636366" : "#FF8E8E93");
        SetColor(resources, "AccentBrush", accent);
        SetColor(resources, "AccentHoverBrush", dark ? Scale(accent, 1.15) : Scale(accent, .9));
        SetColor(resources, "AccentSubtleBrush", Blend(
            accent,
            dark ? Color.FromRgb(28, 28, 30) : Color.FromRgb(242, 242, 247),
            dark ? .2 : .12));
        var primaryText = Contrast(accent, Color.FromRgb(23, 21, 29)) >= Contrast(accent, Colors.White)
            ? Color.FromRgb(23, 21, 29)
            : Colors.White;
        SetColor(resources, "PrimaryButtonForegroundBrush", primaryText);
        SetColor(resources, "SuccessBrush", dark ? "#30D158" : "#248A3D");
        SetColor(resources, "DangerBrush", dark ? "#FF6961" : "#D70015");
        SetColor(resources, "DangerSurfaceBrush", dark ? "#3A2020" : "#FFFFF0F0");
        SetColor(resources, "PaperBrush", "#FFFFFF");
        SetColor(resources, "PaperTextBrush", "#20242A");
    }

    private static void SetColor(ResourceDictionary resources, string key, string value) =>
        SetColor(resources, key, (Color)ColorConverter.ConvertFromString(value));

    private static void SetColor(ResourceDictionary resources, string key, Color color)
    {
        if (resources[key] is SolidColorBrush brush && !brush.IsFrozen)
        {
            brush.Color = color;
            return;
        }
        resources[key] = new SolidColorBrush(color);
    }

    private static Color Scale(Color color, double factor) =>
        Color.FromRgb(
            (byte)Math.Clamp(color.R * factor, 0, 255),
            (byte)Math.Clamp(color.G * factor, 0, 255),
            (byte)Math.Clamp(color.B * factor, 0, 255));

    private static Color Blend(Color foreground, Color background, double amount) =>
        Color.FromRgb(
            (byte)(foreground.R * amount + background.R * (1 - amount)),
            (byte)(foreground.G * amount + background.G * (1 - amount)),
            (byte)(foreground.B * amount + background.B * (1 - amount)));

    private static double Contrast(Color first, Color second)
    {
        static double Luminance(Color color)
        {
            static double Linear(byte channel)
            {
                var value = channel / 255d;
                return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
            }

            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }

        var values = new[] { Luminance(first), Luminance(second) };
        return (values.Max() + .05) / (values.Min() + .05);
    }
}
