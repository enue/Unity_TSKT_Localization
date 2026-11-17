#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TSKT
{
    public class LocalizationKeyBuilder
    {
        readonly List<LocalizationKey> items = new();
        public LocalizationKeyBuilder Prepend(LocalizationKey key)
        {
            if (!key.Empty)
            {
                items.Insert(0, key);
            }
            return this;
        }

        public LocalizationKeyBuilder Append(LocalizationKey key)
        {
            if (!key.Empty)
            {
                items.Add(key);
            }
            return this;
        }
        public LocalizationKeyBuilder AppendLine()
        {
            Append(LocalizationKey.Raw(System.Environment.NewLine));
            return this;
        }
        public LocalizationKeyBuilder AppendLine(LocalizationKey key)
        {
            Append(key);
            AppendLine();
            return this;
        }

        public LocalizationKey ToLocalizationKey()
        {
            // 固定文字列の結合はここで一度にまとめて行う
            return LocalizationKey.ConcatAll(items);
        }

        // 空のキーは追加時に除いているので、要素があれば空ではない
        public bool Empty => items.Count == 0;

        public override string ToString()
        {
            return ToLocalizationKey().Localize();
        }
    }
}
