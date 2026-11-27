#nullable enable
using UnityEngine;
using Cysharp.Text;

namespace TSKT
{
    public readonly partial struct LocalizationKey
    {
        /// <summary>
        /// 言語から文字列を求める手順
        /// </summary>
        abstract class Node
        {
            public abstract string Evaluate(SystemLanguage language);
        }

        sealed class TableKeyNode : Node
        {
            readonly string key;

            public TableKeyNode(string key)
            {
                this.key = key;
            }

            public override string Evaluate(SystemLanguage language)
            {
                return Localization.Get(language, key);
            }
        }

        sealed class TableIndexNode : Node
        {
            readonly int index;

            public TableIndexNode(int index)
            {
                this.index = index;
            }

            public override string Evaluate(SystemLanguage language)
            {
                return Localization.Get(language, index);
            }
        }

        sealed class SmartFormatNode : Node
        {
            readonly LocalizationKey origin;
            readonly (string name, LocalizationKey value)[] args;

            public SmartFormatNode(LocalizationKey origin, (string name, LocalizationKey value)[] args)
            {
                this.origin = origin;
                this.args = args;
            }

            /// <summary>
            /// 引数を1つ足したものを返す
            /// </summary>
            public SmartFormatNode With(string name, LocalizationKey value)
            {
                var newArgs = new (string name, LocalizationKey value)[args.Length + 1];
                System.Array.Copy(args, newArgs, args.Length);
                newArgs[^1] = (name, value);
                return new SmartFormatNode(origin, newArgs);
            }

            public override string Evaluate(SystemLanguage language)
            {
                var values = new (string name, string value)[args.Length];
                for (int i = 0; i < args.Length; ++i)
                {
                    values[i] = (args[i].name, args[i].value.Localize(language));
                }
                return TSKT.Localizations.SmartText.Format(language, origin.Localize(language), values);
            }
        }

        sealed class ReplaceNode : Node
        {
            readonly LocalizationKey origin;
            readonly string key;
            readonly LocalizationKey value;

            public ReplaceNode(LocalizationKey origin, string key, LocalizationKey value)
            {
                this.origin = origin;
                this.key = key;
                this.value = value;
            }

            public override string Evaluate(SystemLanguage language)
            {
                return origin.Localize(language).Replace(key, value.Localize(language));
            }
        }

        sealed class MultiReplaceNode : Node
        {
            readonly LocalizationKey origin;
            readonly (string key, LocalizationKey value)[] replacers;

            public MultiReplaceNode(LocalizationKey origin, (string key, LocalizationKey value)[] replacers)
            {
                this.origin = origin;
                this.replacers = replacers;
            }

            public override string Evaluate(SystemLanguage language)
            {
                using var builder = ZString.CreateStringBuilder();
                builder.Append(origin.Localize(language));
                foreach (var (key, value) in replacers)
                {
                    builder.Replace(key, value.Localize(language));
                }
                return builder.ToString();
            }
        }

        sealed class CharReplaceNode : Node
        {
            readonly LocalizationKey origin;
            readonly char oldChar;
            readonly char newChar;

            public CharReplaceNode(LocalizationKey origin, char oldChar, char newChar)
            {
                this.origin = origin;
                this.oldChar = oldChar;
                this.newChar = newChar;
            }

            public override string Evaluate(SystemLanguage language)
            {
                return origin.Localize(language).Replace(oldChar, newChar);
            }
        }

        sealed class ConcatNode : Node
        {
            public readonly LocalizationKey[] items;

            public ConcatNode(LocalizationKey[] items)
            {
                this.items = items;
            }

            public override string Evaluate(SystemLanguage language)
            {
                using var builder = ZString.CreateStringBuilder();
                foreach (var it in items)
                {
                    builder.Append(it.Localize(language));
                }
                return builder.ToString();
            }
        }

        sealed class TrimNode : Node
        {
            public enum Mode
            {
                Both,
                Start,
                End,
            }

            readonly LocalizationKey origin;
            readonly Mode mode;

            public TrimNode(LocalizationKey origin, Mode mode)
            {
                this.origin = origin;
                this.mode = mode;
            }

            public override string Evaluate(SystemLanguage language)
            {
                var text = origin.Localize(language);
                return mode switch
                {
                    Mode.Start => text.TrimStart(),
                    Mode.End => text.TrimEnd(),
                    _ => text.Trim(),
                };
            }
        }
    }
}
