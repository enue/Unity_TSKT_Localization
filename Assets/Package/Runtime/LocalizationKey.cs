#nullable enable
using System.Collections.Generic;
using UnityEngine;
using R3;
using System;
using Cysharp.Text;

namespace TSKT
{
    public readonly partial struct LocalizationKey
    {
        readonly string? fixedValue;
        readonly Node? node;

        public static LocalizationKey Raw(string rawString)
        {
            return new LocalizationKey(rawString, node: null);
        }

        [Obsolete("use Raw")]
        public static LocalizationKey CreateRaw(string rawString)
        {
            return Raw(rawString);
        }

        LocalizationKey(string? fixedValue, Node? node)
        {
            this.fixedValue = fixedValue;
            this.node = node;
        }

        LocalizationKey(Node node)
        {
            fixedValue = null;
            this.node = node;
        }

        [Obsolete("use FromKey")]
        public LocalizationKey(string key)
        {
            this = FromKey(key);
        }

        public static LocalizationKey FromKey(string key)
        {
            if (Localization.CurrentLanguage.IsCompletedOrDisposed)
            {
                return Raw(Localization.Get(key));
            }
            return new LocalizationKey(new TableKeyNode(key));
        }

        public static LocalizationKey FromKey(int index)
        {
            if (Localization.CurrentLanguage.IsCompletedOrDisposed)
            {
                return Raw(Localization.Get(index));
            }
            return new LocalizationKey(new TableIndexNode(index));
        }

        /// <inheritdoc cref="Format((string name, LocalizationKey value)[])"/>
        public readonly LocalizationKey Format(params (string name, string value)[] args)
        {
            var keys = new (string name, LocalizationKey value)[args.Length];
            for (int i = 0; i < args.Length; ++i)
            {
                keys[i] = (args[i].name, Raw(args[i].value));
            }
            return Format(keys);
        }

        /// <summary>
        /// SmartFormatの書式で、名前つきの引数を埋め込む。
        /// 原文は一度だけ書式化されるので、引数はまとめて渡すこと。
        /// 複数形の規則や数値の表記が言語で変わるので、結果は常に言語に追従する
        /// </summary>
        /// <example>
        /// {name} has {count:plural:an apple|{} apples}<br/>
        /// {rank:ordinal}
        /// </example>
        public readonly LocalizationKey Format(params (string name, LocalizationKey value)[] args)
        {
            if (Empty || args.Length == 0)
            {
                return this;
            }
            return new LocalizationKey(new SmartFormatNode(this, args));
        }

        public readonly LocalizationKey Replace(string key, string value)
        {
            return Replace(key, Raw(value));
        }

        public readonly LocalizationKey Replace(string key, LocalizationKey value)
        {
            if (Fixed && value.Fixed)
            {
                return Raw(Localize().Replace(key, value.Localize()));
            }
            return new LocalizationKey(new ReplaceNode(this, key, value));
        }

        public readonly LocalizationKey Replace(params (string key, string value)[] args)
        {
            var replacers = new (string key, LocalizationKey value)[args.Length];
            for (int i = 0; i < args.Length; ++i)
            {
                replacers[i] = (args[i].key, Raw(args[i].value));
            }
            return Replace(replacers);
        }

        public readonly LocalizationKey Replace(params (string key, LocalizationKey value)[] args)
        {
            var allFixed = Fixed;
            for (int i = 0; allFixed && i < args.Length; ++i)
            {
                allFixed = args[i].value.Fixed;
            }

            var result = new LocalizationKey(new MultiReplaceNode(this, args));
            if (allFixed)
            {
                return Raw(result.Localize());
            }
            return result;
        }

        public readonly LocalizationKey Replace(char oldChar, char newChar)
        {
            if (Fixed)
            {
                return Raw(Localize().Replace(oldChar, newChar));
            }
            return new LocalizationKey(new CharReplaceNode(this, oldChar, newChar));
        }

        public readonly LocalizationKey Concat(LocalizationKey right)
        {
            if (Fixed && right.Fixed)
            {
                return Raw(ZString.Concat(Localize(), right.Localize()));
            }
            return new LocalizationKey(new ConcatNode(new[] { this, right }));
        }

        public readonly LocalizationKey Concat(params LocalizationKey[] values)
        {
            var items = new List<LocalizationKey>(values.Length + 1)
            {
                this
            };
            items.AddRange(values);
            return ConcatAll(items);
        }

        /// <summary>
        /// 並び順のまま連結する。隣り合う固定文字列は1つにまとめ、入れ子の連結は展開する
        /// </summary>
        internal static LocalizationKey ConcatAll(List<LocalizationKey> items)
        {
            if (items.Count == 0)
            {
                return default;
            }
            if (items.Count == 1)
            {
                return items[0];
            }

            var merged = new List<LocalizationKey>(items.Count);
            var fixedBuffer = ZString.CreateStringBuilder();
            try
            {
                foreach (var it in items)
                {
                    AppendTo(merged, ref fixedBuffer, it);
                }
                FlushFixed(merged, ref fixedBuffer);
            }
            finally
            {
                fixedBuffer.Dispose();
            }

            if (merged.Count == 0)
            {
                return default;
            }
            if (merged.Count == 1)
            {
                return merged[0];
            }
            return new LocalizationKey(new ConcatNode(merged.ToArray()));

            static void AppendTo(List<LocalizationKey> merged, ref Utf16ValueStringBuilder fixedBuffer, in LocalizationKey item)
            {
                if (item.node == null)
                {
                    // 固定文字列はバッファに溜めておき、まとめて1つの文字列にする
                    fixedBuffer.Append(item.fixedValue);
                }
                else if (item.node is ConcatNode concat)
                {
                    foreach (var child in concat.items)
                    {
                        AppendTo(merged, ref fixedBuffer, child);
                    }
                }
                else
                {
                    FlushFixed(merged, ref fixedBuffer);
                    merged.Add(item);
                }
            }

            static void FlushFixed(List<LocalizationKey> merged, ref Utf16ValueStringBuilder fixedBuffer)
            {
                if (fixedBuffer.Length > 0)
                {
                    merged.Add(Raw(fixedBuffer.ToString()));
                    fixedBuffer.Clear();
                }
            }
        }

        public readonly LocalizationKey Trim()
        {
            if (Fixed)
            {
                return Raw(Localize().Trim());
            }
            return new LocalizationKey(new TrimNode(this, TrimNode.Mode.Both));
        }

        public readonly LocalizationKey TrimStart()
        {
            if (Fixed)
            {
                return Raw(Localize().TrimStart());
            }
            return new LocalizationKey(new TrimNode(this, TrimNode.Mode.Start));
        }

        public readonly LocalizationKey TrimEnd()
        {
            if (Fixed)
            {
                return Raw(Localize().TrimEnd());
            }
            return new LocalizationKey(new TrimNode(this, TrimNode.Mode.End));
        }

        /// <summary>
        /// 現在の言語での文字列を返す
        /// </summary>
        public readonly string Localize()
        {
            if (node != null)
            {
                return node.Evaluate(Localization.CurrentLanguage.CurrentValue);
            }
            return fixedValue ?? "";
        }

        /// <summary>
        /// 指定した言語での文字列を返す
        /// </summary>
        public readonly string Localize(SystemLanguage language)
        {
            if (node != null)
            {
                return node.Evaluate(language);
            }
            return fixedValue ?? "";
        }

        public override readonly string ToString()
        {
            return Localize();
        }

        public readonly bool Empty
        {
            get
            {
                return node == null && string.IsNullOrEmpty(fixedValue);
            }
        }

        public bool Fixed => node == null;

        public Observable<string> ToObservable()
        {
            if (node != null)
            {
                return Localization.CurrentLanguage.Select(node, static (_language, _node) => _node.Evaluate(_language));
            }
            return Observable.Return(Localize());
        }

#if TSKT_UI_SUPPORT
        public void SubscribeToText(UnityEngine.UI.Text text, int throttleFrame = 0)
        {
            if (throttleFrame == 0)
            {
                TextSubscriber.Subscribe(text, ToObservable());
            }
            else
            {
                TextSubscriber.Subscribe(text, ToObservable().ThrottleLastFrame(throttleFrame));
            }
        }

        public void SubscribeToText(TMPro.TMP_Text text)
        {
            TextSubscriber.Subscribe(text, ToObservable());
        }
#endif
        public static LocalizationKey Join(in LocalizationKey separator, IEnumerable<LocalizationKey> values)
        {
            var items = new List<LocalizationKey>();
            foreach (var it in values)
            {
                if (items.Count > 0)
                {
                    items.Add(separator);
                }
                items.Add(it);
            }
            return ConcatAll(items);
        }

        public static LocalizationKey Join(in LocalizationKey separator, params LocalizationKey[] values)
        {
            return Join(separator, (IEnumerable<LocalizationKey>)values);
        }
    }
}
