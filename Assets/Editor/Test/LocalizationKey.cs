using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using System.Linq;
using R3;

namespace TSKT.Tests
{
    public class LocalizationKeyTest
    {
        TestTableScope scope;

        [SetUp]
        public void SetUp()
        {
            scope = new TestTableScope();
        }

        [TearDown]
        public void TearDown()
        {
            scope.Dispose();
        }

        [Test]
        public void Replace()
        {
            var hoge = LocalizationKey.Raw("hogehoge");
            var fuga = hoge.Replace(("hoge", "fuga"));
            var piyo = fuga.Replace(("fuga", "piyo"));

            Assert.AreEqual("fugafuga", fuga.Localize());
            Assert.AreEqual("piyopiyo", piyo.Localize());
        }

        [Test]
        public void ReplaceFollowsLanguage()
        {
            // word : 日本語 "hogehoge" / 英語 "hoge"
            var key = LocalizationKey.FromKey("word").Replace(("hoge", "fuga"), ("fuga", "piyo"));

            Assert.False(key.Fixed);
            Assert.AreEqual("piyopiyo", key.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("piyo", key.Localize());
        }

        [Test]
        public void ReplaceKeysFollowsLanguage()
        {
            // pattern : 日本語 "{a}-{b}" / 英語 "{b}+{a}"
            // count : 日本語 "1" / 英語 "3"
            var key = LocalizationKey.FromKey("pattern").Replace(
                ("{a}", LocalizationKey.Raw("1")),
                ("{b}", LocalizationKey.FromKey("count")));

            Assert.AreEqual("1-1", key.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("3+1", key.Localize());
        }

        [Test]
        public void SingleReplaceFollowsLanguage()
        {
            // 原文だけが変化する
            var originOnly = LocalizationKey.FromKey("pattern").Replace("{a}", "x");
            // 値だけが変化する
            var valueOnly = LocalizationKey.Raw("[{a}]").Replace("{a}", LocalizationKey.FromKey("letter"));

            Assert.AreEqual("x-{b}", originOnly.Localize());
            Assert.AreEqual("[b]", valueOnly.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("{b}+x", originOnly.Localize());
            Assert.AreEqual("[z]", valueOnly.Localize());
        }

        [Test]
        public void SmartReplaceFollowsLanguage()
        {
            // plural : 日本語 "りんご{value}個" / 英語は複数形の書式
            // count : 日本語 "1" / 英語 "3"

            // 両方が変化する
            var both = LocalizationKey.FromKey("plural").SmartReplace("{value}", LocalizationKey.FromKey("count"));
            // 原文だけが変化する
            var originOnly = LocalizationKey.FromKey("plural").SmartReplace("value", "1");
            // 値だけが変化する
            var valueOnly = LocalizationKey.Raw("{value:ordinal}").SmartReplace("{value}", LocalizationKey.FromKey("count"));

            Assert.AreEqual("りんご1個", both.Localize());
            Assert.AreEqual("りんご1個", originOnly.Localize());
            Assert.AreEqual("1st", valueOnly.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("3 apples", both.Localize());
            Assert.AreEqual("an apple", originOnly.Localize());
            Assert.AreEqual("3rd", valueOnly.Localize());
        }

        [Test]
        public void SmartReplaceFormatsAllArgumentsAtOnce()
        {
            Localization.CurrentLanguage.Value = SystemLanguage.English;

            var key = LocalizationKey.Raw("{name} has {count:plural:an apple|{} apples}")
                .SmartReplace("name", "{count}")
                .SmartReplace("count", "2");

            // 置換後の文字列に含まれる波括弧は、もう書式として読まれない
            Assert.AreEqual("{count} has 2 apples", key.Localize());
        }

        [Test]
        public void SmartReplaceKeepsUnknownPlaceholder()
        {
            var key = LocalizationKey.FromKey("pattern").SmartReplace("a", "x");

            Assert.AreEqual("x-{b}", key.Localize());
        }

        [Test]
        public void SmartReplaceKeepsTextOfNumber()
        {
            var key = LocalizationKey.Raw("{hour}:{minute}")
                .SmartReplace("hour", "7")
                .SmartReplace("minute", "05");

            Assert.AreEqual("7:05", key.Localize());
        }

        [Test]
        [TestCase("1", "1 яблоко")]
        [TestCase("3", "3 яблока")]
        [TestCase("5", "5 яблок")]
        [TestCase("21", "21 яблоко")]
        public void SmartReplaceUsesPluralRuleOfLanguage(string count, string expected)
        {
            var key = LocalizationKey.Raw("{n} {n:plural:яблоко|яблока|яблок}").SmartReplace("n", count);

            Assert.AreEqual(expected, key.Localize(SystemLanguage.Russian));
        }

        [Test]
        public void PlaceholderNames()
        {
            CollectionAssert.AreEqual(
                new[] { "hour", "minute" },
                Localizations.SmartText.GetPlaceholderNames("It's {hour}:{minute} now, {hour}"));
            CollectionAssert.AreEqual(
                new[] { "count", "name" },
                Localizations.SmartText.GetPlaceholderNames("{count:plural:{name} has an apple|{name} has {} apples}"));
            CollectionAssert.IsEmpty(Localizations.SmartText.GetPlaceholderNames("no placeholder"));
        }

        [Test]
        public void TrimAndCharReplaceFollowLanguage()
        {
            var key = LocalizationKey.Raw("  ").Concat(LocalizationKey.FromKey("word")).Concat(LocalizationKey.Raw(" "));

            Assert.AreEqual("hogehoge", key.Trim().Localize());
            Assert.AreEqual("hogehoge ", key.TrimStart().Localize());
            Assert.AreEqual("  hogehoge", key.TrimEnd().Localize());
            Assert.AreEqual("  hugehuge ", key.Replace('o', 'u').Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("hoge", key.Trim().Localize());
            Assert.AreEqual("  huge ", key.Replace('o', 'u').Localize());
        }

        [Test]
        public void LocalizeWithLanguage()
        {
            var key = LocalizationKey.FromKey("word").Concat(LocalizationKey.Raw("!"));

            // 現在の言語を変えずに、指定した言語の文字列を得られる
            Assert.AreEqual("hoge!", key.Localize(SystemLanguage.English));
            Assert.AreEqual("hogehoge!", key.Localize(SystemLanguage.Japanese));
            Assert.AreEqual("hogehoge!", key.Localize());
            Assert.AreEqual("raw", LocalizationKey.Raw("raw").Localize(SystemLanguage.English));
        }

        [Test]
        public void ObservableEmitsOncePerLanguageChange()
        {
            // 言語に追従する値を複数組み合わせても、言語切り替え1回につき通知は1回
            var key = LocalizationKey.FromKey("pattern").Replace(
                ("{a}", LocalizationKey.FromKey("count")),
                ("{b}", LocalizationKey.FromKey("letter")));

            var received = new List<string>();
            using var subscription = key.ToObservable().Subscribe(received.Add);

            Localization.CurrentLanguage.Value = SystemLanguage.English;

            CollectionAssert.AreEqual(new[] { "1-b", "z+3" }, received);
        }

        [Test]
        public void ToStringReturnsLocalizedText()
        {
            var raw = LocalizationKey.Raw("hoge");
            Assert.AreEqual("hoge", raw.ToString());
            Assert.AreEqual("[hoge]", $"[{raw}]");

            var key = LocalizationKey.FromKey("word");
            Assert.AreEqual("hogehoge", key.ToString());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("hoge", key.ToString());

            Assert.AreEqual("", default(LocalizationKey).ToString());
        }

        [Test]
        public void Fixed()
        {
            Assert.True(LocalizationKey.Raw("hoge").Fixed);
            Assert.False(LocalizationKey.FromKey("hoge").Fixed);
            Assert.False(LocalizationKey.FromKey(0).Fixed);
            Assert.True(LocalizationKey.Raw("hoge").Replace(("hoge", "piyo")).Fixed);
            Assert.False(LocalizationKey.Raw("hoge").Replace(("hoge", LocalizationKey.FromKey("k"))).Fixed);
            Assert.True(LocalizationKey.Raw("hoge").Replace(("hoge", LocalizationKey.Raw("piyo"))).Fixed);
        }

        [Test]
        public void Concat()
        {
            var left = LocalizationKey.Raw("hoge");
            var right = LocalizationKey.Raw("fuga");
            var hogefuga = left.Concat(right);
            Assert.AreEqual("hogefuga", hogefuga.Localize());
        }

        [Test]
        public void Join()
        {
            var key = LocalizationKey.Join(
                LocalizationKey.Raw(", "),
                LocalizationKey.Raw("hoge"),
                LocalizationKey.Raw("fuga"),
                LocalizationKey.Raw("piyo"));
            Assert.AreEqual("hoge, fuga, piyo", key.Localize());
        }

        [Test]
        public void JoinFollowsLanguage()
        {
            // letter : 日本語 "b" / 英語 "z"、count : 日本語 "1" / 英語 "3"
            var key = LocalizationKey.Join(
                LocalizationKey.Raw(", "),
                LocalizationKey.FromKey("letter"),
                LocalizationKey.Raw("x"),
                LocalizationKey.FromKey("count"));

            Assert.False(key.Fixed);
            Assert.AreEqual("b, x, 1", key.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("z, x, 3", key.Localize());
        }

        [Test]
        public void ConcatManyFollowsLanguage()
        {
            var key = LocalizationKey.Raw("[").Concat(
                LocalizationKey.Raw("<"),
                LocalizationKey.FromKey("letter"),
                LocalizationKey.Raw(">"),
                LocalizationKey.Raw("]"));

            Assert.AreEqual("[<b>]", key.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("[<z>]", key.Localize());

            // 固定文字列だけなら、結果も固定文字列になる
            Assert.True(LocalizationKey.Raw("a").Concat(LocalizationKey.Raw("b"), LocalizationKey.Raw("c")).Fixed);
        }

        [Test]
        [TestCase("{value}", "{value}", "hogehoge", "hogehoge")]
        [TestCase("{value:ordinal}", "{value}", "1", "1st")]
        [TestCase("{value:ordinal}", "{value}", "2", "2nd")]
        [TestCase("{value:ordinal}", "{value}", "3", "3rd")]
        [TestCase("{value:ordinal}", "{value}", "4", "4th")]
        [TestCase("{value:ordinal}", "{value}", "11", "11th")]
        [TestCase("{value:ordinal}", "{value}", "12", "12th")]
        [TestCase("{value:ordinal}", "{value}", "13", "13th")]
        [TestCase("{value:ordinal}", "{value}", "21", "21st")]
        [TestCase("{value:ordinal}", "{value}", "22", "22nd")]
        [TestCase("{value:ordinal}", "{value}", "23", "23rd")]
        [TestCase("fuga {value:ordinal} piyo", "{value}", "23", "fuga 23rd piyo")]
        [TestCase("fuga {value:ordinal:} piyo", "{value}", "23", "fuga 23rd piyo")]
        [TestCase("{value:N0}", "{value}", "1234567", "1,234,567")]
        [TestCase("{value:plural:an apple|{} apples}", "{value}", "1", "an apple")]
        [TestCase("{value:plural:an apple|{} apples}", "{value}", "461", "461 apples")]
        [TestCase("hoge {value:plural:an apple|{} apples} fuga", "{value}", "461", "hoge 461 apples fuga")]
        public void SmartReplace(string original, string key, string replacer, string expected)
        {
            Localization.CurrentLanguage.Value = SystemLanguage.English;

            var text = LocalizationKey.Raw(original)
                .SmartReplace(key, LocalizationKey.Raw(replacer));
            Assert.AreEqual(expected, text.Localize());
        }
    }
}

