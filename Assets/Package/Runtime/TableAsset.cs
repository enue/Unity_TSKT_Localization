#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.IO;

namespace TSKT.Localizations
{
    [CreateAssetMenu(fileName = "TableAsset", menuName = "TSKT/Localization Table", order = 1023)]
    public class TableAsset : ScriptableObject
    {
        public string[] sortedKeys = default!;
        public Table.Language[] languages = default!;

        public Table Table
        {
            get => new(sortedKeys, languages);
            set
            {
                sortedKeys = value.sortedKeys;
                languages = value.languages;
            }
        }

#if UNITY_EDITOR

        public string  GenerateCode(System.Text.RegularExpressions.Regex replacerRegex, bool smartReplace)
        {
            var builder = new System.Text.StringBuilder();
            builder.AppendLine("namespace TSKT");
            builder.AppendLine("{");

            var identifiers = sortedKeys.Select(_ =>
                _.Replace('.', '_')
                .Replace("%", "percent")
                .Replace("+", "plus")
                .Replace("\'", "quotation")
                .Replace("?", "question")
                .Replace("？", "question"));

            {
                builder.AppendLine("    public static class TableKey");
                builder.AppendLine("    {");
                var index = 0;
                foreach (var identifier in identifiers)
                {
                    builder.AppendLine($"        public const int {identifier} = {index};");
                    ++index;
                }
                builder.AppendLine("    }");
            }

            builder.AppendLine();

            {
                builder.AppendLine("    public static class AutoLocalizationKey");
                builder.AppendLine("    {");

                foreach (var (identifier, index) in identifiers.Select((_, i) => (_, i)))
                {
                    // 生成するメソッドの引数名
                    string[]? args;
                    // Replaceで置き換える文字列。SmartFormatを使うときはnull
                    string[]? replacers = null;
                    string? comment = null;

                    if (languages != null
                        && languages.Length > 0
                        && languages[0].words != null
                        && languages[0].words.Length > index
                        && languages[0].words[index] != null)
                    {
                        var word = languages[0].words[index];

                        if (smartReplace)
                        {
                            // {count:plural:...}のような書式つきのプレースホルダも拾うため、SmartFormatに解析させる
                            args = SmartText.GetPlaceholderNames(word);
                        }
                        else
                        {
                            replacers = replacerRegex.Matches(word)
                                .Select(_ => _.Value)
                                .ToArray();
                            args = replacers
                                .Select(_ => _[1..^1])
                                .ToArray();
                        }

                        word = word
                            .Replace("<", "&lt;")
                            .Replace(">", "&gt;")
                            .Replace("\r", null)
                            .Replace("\n", "<br/>");

                        // https://github.com/google/material-design-icons/issues/813#issuecomment-401601344
                        foreach (var it in word)
                        {
                            if (it >= 0xe000 && it <= 0xf000)
                            {
                                word = word.Replace(it.ToString(), $"\\u{((int)it):X}");
                            }
                        }
                        comment = word;
                    }
                    else
                    {
                        args = null;
                    }

                    if (args == null || args.Length == 0)
                    {
                        AppendComment();
                        builder.AppendLine($"        public static LocalizationKey {identifier} => LocalizationKey.FromKey(TableKey.{identifier});");
                    }
                    else if (replacers == null)
                    {
                        // SmartFormat。引数はLocalizationKeyとstringの両方で受けられるようにする
                        var pairs = string.Join(", ", args.Select(_ => $"(\"{_}\", {_})"));
                        foreach (var type in new[] { "LocalizationKey", "string" })
                        {
                            AppendComment();
                            builder.Append($"        public static LocalizationKey {identifier}({ToParameters(type)})");
                            builder.AppendLine($" => LocalizationKey.FromKey(TableKey.{identifier}).Format({pairs});");
                        }
                    }
                    else
                    {
                        AppendComment();
                        builder.Append($"        public static LocalizationKey {identifier}({ToParameters("LocalizationKey")})");
                        builder.Append($" => LocalizationKey.FromKey(TableKey.{identifier})");

                        if (replacers.Length == 1)
                        {
                            builder.AppendLine($".Replace(\"{replacers[0]}\", {args[0]});");
                        }
                        else
                        {
                            var pairs = string.Join(", ", replacers.Zip(args, (replacer, arg) => $"(\"{replacer}\", {arg})"));
                            builder.AppendLine($".Replace({pairs});");
                        }
                    }

                    void AppendComment()
                    {
                        if (!string.IsNullOrEmpty(comment))
                        {
                            builder.AppendLine("        /// <summary>");
                            builder.AppendLine($"        /// {comment}");
                            builder.AppendLine("        /// </summary>");
                        }
                    }

                    string ToParameters(string type)
                    {
                        return string.Join(", ", args!.Select(_ => $"{type} {_}"));
                    }
                }
                builder.AppendLine("    }");
            }

            builder.AppendLine("}");
            return builder.ToString();
        }
#endif
    }
}
