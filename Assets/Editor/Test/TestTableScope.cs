using UnityEngine;
using TSKT.Localizations;

namespace TSKT.Tests
{
    /// <summary>
    /// テスト用のテーブルを設定し、Disposeで元に戻す
    /// </summary>
    public sealed class TestTableScope : System.IDisposable
    {
        readonly SystemLanguage previousLanguage;

        public TestTableScope()
        {
            previousLanguage = Localization.CurrentLanguage.Value;

            Localization.SetTable(new Table(
                new[] { "count", "letter", "pattern", "plural", "word" },
                new[]
                {
                    new Table.Language
                    {
                        code = SystemLanguage.Japanese,
                        words = new[] { "1", "b", "{a}-{b}", "{{value}:plural:an apple|_ apples}", "hogehoge" },
                    },
                    new Table.Language
                    {
                        code = SystemLanguage.English,
                        words = new[] { "3", "z", "{b}+{a}", "{{value}:ordinal}", "hoge" },
                    },
                }));
            Localization.CurrentLanguage.Value = SystemLanguage.Japanese;
        }

        public void Dispose()
        {
            Localization.CurrentLanguage.Value = previousLanguage;
            // テーブルを未設定に戻す手段がないので、空のテーブルを設定する
            Localization.SetTable(new Table(new string[0], new Table.Language[0]));
        }
    }
}
