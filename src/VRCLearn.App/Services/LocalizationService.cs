using System.ComponentModel;
using System.Globalization;
using System.Resources;
using VRCLearn.Core.Configuration;

namespace VRCLearn.App.Services;

/// <summary>语言包。<paramref name="Code"/> 是 BCP 47 语言代码。</summary>
public sealed record LanguagePack(string Code, string Display);

public sealed class LocalizationService : INotifyPropertyChanged
{
    /// <summary>语言包中标注语言名的键。</summary>
    public const string LanguageKey = "@language";

    private const string ResourceBaseName = "VRCLearn.App.Localization.Strings";
    private const string FallbackCode = "zh-Hans";

    private static readonly string[] SupportedCodes = ["en", "zh-Hans", "zh-Hant"];
    private static readonly ResourceManager Resources = new(ResourceBaseName, typeof(LocalizationService).Assembly);

    private CultureInfo _culture = CultureInfo.GetCultureInfo(FallbackCode);

    public LocalizationService()
    {
        Instance = this;
        Packs = [.. SupportedCodes.Select(code => new LanguagePack(code, Display(code)))];
        Apply("");
    }

    public static LocalizationService Instance { get; private set; } = null!;

    /// <summary>内置语言包。</summary>
    public IReadOnlyList<LanguagePack> Packs { get; }

    public string CurrentLanguage { get; private set; } = "";

    public string this[string key] => Resources.GetString(key, _culture) ?? key;

    public string Format(string key, params object?[] arguments)
    {
        var format = this[key];

        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, arguments);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    public string FormatDiskSpace(InsufficientDiskSpaceException exception) =>
        Format(
            "DiskSpace.NotEnough",
            SizeText.Format(exception.RequiredBytes),
            SizeText.Format(exception.AvailableBytes));

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Apply(string language)
    {
        CurrentLanguage = Resolve(language);
        _culture = CultureInfo.GetCultureInfo(CurrentLanguage);

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }

    private static string Display(string code) =>
        Resources.GetString(LanguageKey, CultureInfo.GetCultureInfo(code)) ?? code;

    private string Resolve(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return FindCulture(CultureInfo.CurrentUICulture) ?? Fallback();
        }

        return Find(language) ?? Fallback();
    }

    private string? FindCulture(CultureInfo culture)
    {
        for (var current = culture; current is { Name.Length: > 0 }; current = current.Parent)
        {
            if (Find(current.Name) is { } matched)
            {
                return matched;
            }
        }

        var prefix = $"{culture.TwoLetterISOLanguageName}-";

        return Packs
            .FirstOrDefault(x => x.Code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            ?.Code;
    }

    private string? Find(string code) =>
        Packs.FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))?.Code;

    private string Fallback() => Find(FallbackCode) ?? Packs[0].Code;
}
