#nullable enable
using System.Collections.Generic;
using System.Globalization;
using SmartFormat;
using SmartFormat.Core.Extensions;
using SmartFormat.Core.Parsing;
using SmartFormat.Core.Settings;
using SmartFormat.Extensions;
using UnityEngine;

namespace TSKT.Localizations
{
    /// <summary>
    /// SmartFormatによる書式化
    /// </summary>
    public static class SmartText
    {
        sealed class OrdinalFormatter : IFormatter
        {
            public string Name { get; set; } = "ordinal";
            public bool CanAutoDetect { get; set; } = true;

            public bool TryEvaluateFormat(IFormattingInfo formattingInfo)
            {
                // SmartFormatは{value:ordinal}のordinalを書式文字列として読むので、
                // 正式な書き方の{value:ordinal:}に加えて、この省略形も受け付ける
                if (string.IsNullOrEmpty(formattingInfo.Placeholder?.FormatterName)
                    && formattingInfo.Format?.RawText != Name)
                {
                    return false;
                }
                formattingInfo.Write(Localization.ToOrdinal(formattingInfo.CurrentValue?.ToString() ?? ""));
                return true;
            }
        }

        static SmartFormatter? formatter;
        static SmartFormatter Formatter => formatter ??= CreateFormatter();

        static readonly Dictionary<SystemLanguage, CultureInfo> cultures = new();

        static SmartFormatter CreateFormatter()
        {
            var settings = new SmartSettings();
            // 引数が渡されなかったプレースホルダや、書式として読めない波括弧はそのまま残す
            settings.Parser.ErrorAction = ParseErrorAction.MaintainTokens;
            settings.Formatter.ErrorAction = FormatErrorAction.MaintainTokens;

            // リフレクションを使う拡張は入れない
            var result = new SmartFormatter(settings);
            result.AddExtensions(new DictionarySource(), new DefaultSource());
            result.AddExtensions(
                new PluralLocalizationFormatter(),
                new ConditionalFormatter(),
                new ChooseFormatter(),
                new DefaultFormatter());
            // 自作の拡張は末尾に追加されてDefaultFormatterに先を越されるので、先頭に入れる
            result.InsertExtension(0, new OrdinalFormatter());
            return result;
        }

        public static string Format(SystemLanguage language, string template, IReadOnlyList<(string name, string value)> args)
        {
            if (template.IndexOf('{') < 0)
            {
                return template;
            }

            var source = new Dictionary<string, object?>(args.Count);
            foreach (var (name, value) in args)
            {
                source[name] = ToArgument(value);
            }
            return Formatter.Format(GetCulture(language), template, source);
        }

        /// <summary>
        /// 複数形の書式は数値にしか反応しないので、整数として読める文字列は整数で渡す
        /// </summary>
        static object ToArgument(string value)
        {
            if (long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                && number.ToString(CultureInfo.InvariantCulture) == value)
            {
                return number;
            }
            return value;
        }

        /// <summary>
        /// 書式に含まれるプレースホルダの名前を、出現順に重複なく返す
        /// </summary>
        public static string[] GetPlaceholderNames(string template)
        {
            var result = new List<string>();
            if (template.IndexOf('{') >= 0)
            {
                using var format = Formatter.Parser.ParseFormat(template);
                Collect(format, result);
            }
            return result.ToArray();

            static void Collect(Format format, List<string> result)
            {
                foreach (var item in format.Items)
                {
                    if (item is not Placeholder placeholder)
                    {
                        continue;
                    }
                    var selectors = placeholder.GetSelectors();
                    if (selectors.Count > 0)
                    {
                        var name = selectors[0].RawText;
                        if (IsIdentifier(name) && !result.Contains(name))
                        {
                            result.Add(name);
                        }
                    }
                    if (placeholder.Format != null)
                    {
                        Collect(placeholder.Format, result);
                    }
                }
            }

            static bool IsIdentifier(string name)
            {
                if (name.Length == 0 || char.IsDigit(name[0]))
                {
                    return false;
                }
                foreach (var it in name)
                {
                    if (!char.IsLetterOrDigit(it) && it != '_')
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        static CultureInfo GetCulture(SystemLanguage language)
        {
            if (!cultures.TryGetValue(language, out var result))
            {
                try
                {
                    result = CultureInfo.GetCultureInfo(GetCultureName(language));
                }
                catch (CultureNotFoundException)
                {
                    result = CultureInfo.InvariantCulture;
                }
                cultures.Add(language, result);
            }
            return result;
        }

        static string GetCultureName(SystemLanguage language)
        {
            return language switch
            {
                SystemLanguage.Afrikaans => "af",
                SystemLanguage.Arabic => "ar",
                SystemLanguage.Basque => "eu",
                SystemLanguage.Belarusian => "be",
                SystemLanguage.Bulgarian => "bg",
                SystemLanguage.Catalan => "ca",
                SystemLanguage.Chinese => "zh",
                SystemLanguage.ChineseSimplified => "zh-Hans",
                SystemLanguage.ChineseTraditional => "zh-Hant",
                SystemLanguage.Czech => "cs",
                SystemLanguage.Danish => "da",
                SystemLanguage.Dutch => "nl",
                SystemLanguage.English => "en",
                SystemLanguage.Estonian => "et",
                SystemLanguage.Faroese => "fo",
                SystemLanguage.Finnish => "fi",
                SystemLanguage.French => "fr",
                SystemLanguage.German => "de",
                SystemLanguage.Greek => "el",
                SystemLanguage.Hebrew => "he",
                SystemLanguage.Hindi => "hi",
                SystemLanguage.Hungarian => "hu",
                SystemLanguage.Icelandic => "is",
                SystemLanguage.Indonesian => "id",
                SystemLanguage.Italian => "it",
                SystemLanguage.Japanese => "ja",
                SystemLanguage.Korean => "ko",
                SystemLanguage.Latvian => "lv",
                SystemLanguage.Lithuanian => "lt",
                SystemLanguage.Norwegian => "nb",
                SystemLanguage.Polish => "pl",
                SystemLanguage.Portuguese => "pt",
                SystemLanguage.Romanian => "ro",
                SystemLanguage.Russian => "ru",
                SystemLanguage.SerboCroatian => "sr",
                SystemLanguage.Slovak => "sk",
                SystemLanguage.Slovenian => "sl",
                SystemLanguage.Spanish => "es",
                SystemLanguage.Swedish => "sv",
                SystemLanguage.Thai => "th",
                SystemLanguage.Turkish => "tr",
                SystemLanguage.Ukrainian => "uk",
                SystemLanguage.Vietnamese => "vi",
                _ => "",
            };
        }
    }
}
