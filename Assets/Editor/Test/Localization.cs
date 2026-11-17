using UnityEngine;
using System.Collections.Generic;
using NUnit.Framework;
using R3;
using TSKT.Localizations;

namespace TSKT.Tests
{
    public class LocalizationTest
    {
        SystemLanguage previousLanguage;

        [SetUp]
        public void SetUp()
        {
            previousLanguage = Localization.CurrentLanguage.Value;
        }

        [TearDown]
        public void TearDown()
        {
            Localization.CurrentLanguage.Value = previousLanguage;
            Localization.SetTable(new Table(new string[0], new Table.Language[0]));
        }

        static Table CreateTable(string suffix)
        {
            return new Table(
                new[] { "a", "b" },
                new[]
                {
                    new Table.Language { code = SystemLanguage.Japanese, words = new[] { "あ" + suffix, "い" + suffix } },
                    new Table.Language { code = SystemLanguage.English, words = new[] { "A" + suffix, "B" + suffix } },
                });
        }

        [Test]
        public void FromIndex()
        {
            Localization.SetTable(CreateTable(""));
            Localization.CurrentLanguage.Value = SystemLanguage.Japanese;

            var a = LocalizationKey.FromKey(0);
            var b = LocalizationKey.FromKey(1);
            var a2 = LocalizationKey.FromKey(0);

            Assert.False(a.Fixed);
            Assert.AreEqual("あ", a.Localize());
            Assert.AreEqual("い", b.Localize());
            Assert.AreEqual("あ", a2.Localize());

            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("A", a.Localize());
            Assert.AreEqual("B", b.Localize());
            Assert.AreEqual("A", a2.Localize());
        }

        [Test]
        public void FromIndexFollowsTableChange()
        {
            Localization.SetTable(CreateTable(""));
            Localization.CurrentLanguage.Value = SystemLanguage.English;

            var before = LocalizationKey.FromKey(0);
            Assert.AreEqual("A", before.Localize());

            Localization.SetTable(CreateTable("2"));
            var after = LocalizationKey.FromKey(0);

            // 差し替え前に作ったキーも、新しいテーブルを参照する
            Assert.AreEqual("A2", before.Localize());
            Assert.AreEqual("A2", after.Localize());
        }

        [Test]
        public void FromIndexSubscribers()
        {
            Localization.SetTable(CreateTable(""));
            Localization.CurrentLanguage.Value = SystemLanguage.Japanese;

            // 同じインデックスのキーを複数購読しても、それぞれに値が届く
            var first = new List<string>();
            var second = new List<string>();
            using var subscription1 = LocalizationKey.FromKey(1).ToObservable().Subscribe(first.Add);
            using var subscription2 = LocalizationKey.FromKey(1).ToObservable().Subscribe(second.Add);

            Localization.CurrentLanguage.Value = SystemLanguage.English;

            CollectionAssert.AreEqual(new[] { "い", "B" }, first);
            CollectionAssert.AreEqual(new[] { "い", "B" }, second);
        }

        [Test]
        public void FromIndexWithoutCache()
        {
            // テーブルの範囲外のインデックスでも、キーの生成自体は失敗しない
            Localization.SetTable(CreateTable(""));
            Assert.False(LocalizationKey.FromKey(-1).Fixed);
            Assert.False(LocalizationKey.FromKey(100).Fixed);
        }
    }
}
