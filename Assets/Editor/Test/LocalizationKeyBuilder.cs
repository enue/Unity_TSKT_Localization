using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using System.Linq;
using R3;

namespace TSKT.Tests
{
    public class LocalizationKeyBuilderTest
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
        public void CompareStringBuilder()
        {
            var builder = new LocalizationKeyBuilder();
            builder.AppendLine();
            builder.Append(LocalizationKey.Raw("hoge"));
            builder.AppendLine(LocalizationKey.Raw("fuga"));

            var stringBuilder = new System.Text.StringBuilder();
            stringBuilder.AppendLine();
            stringBuilder.Append("hoge");
            stringBuilder.AppendLine("fuga");

            Assert.AreEqual(stringBuilder.ToString(), builder.ToLocalizationKey().Localize());
        }

        [Test]
        public void Prepend()
        {
            var builder = new LocalizationKeyBuilder();
            builder.Append(LocalizationKey.Raw("b"));
            builder.Prepend(LocalizationKey.Raw("a"));

            Assert.AreEqual("ab", builder.ToString());
        }

        [Test]
        public void PrependToLanguageKey()
        {
            // letter : 日本語 "b" / 英語 "z"
            var builder = new LocalizationKeyBuilder();
            builder.Append(LocalizationKey.FromKey("letter"));
            builder.Append(LocalizationKey.Raw("c"));
            builder.Prepend(LocalizationKey.Raw("a"));

            Assert.AreEqual("abc", builder.ToString());
            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("azc", builder.ToString());
        }

        [Test]
        public void NestedBuilder()
        {
            var inner = new LocalizationKeyBuilder();
            inner.Append(LocalizationKey.Raw("("));
            inner.Append(LocalizationKey.FromKey("letter"));
            inner.Append(LocalizationKey.Raw(")"));

            var outer = new LocalizationKeyBuilder();
            outer.Append(LocalizationKey.Raw("a"));
            outer.Append(inner.ToLocalizationKey());
            outer.Append(LocalizationKey.Raw("c"));

            Assert.AreEqual("a(b)c", outer.ToString());
            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("a(z)c", outer.ToString());
        }

        [Test]
        public void EmptyBuilder()
        {
            var builder = new LocalizationKeyBuilder();
            Assert.True(builder.Empty);

            builder.Append(default);
            builder.Append(LocalizationKey.Raw(""));
            Assert.True(builder.Empty);
            Assert.AreEqual("", builder.ToString());

            builder.Append(LocalizationKey.Raw("a"));
            Assert.False(builder.Empty);
        }

        [Test]
        public void ManyFixed()
        {
            var builder = new LocalizationKeyBuilder();
            var stringBuilder = new System.Text.StringBuilder();
            for (int i = 0; i < 200; ++i)
            {
                builder.Append(LocalizationKey.Raw("ab"));
                stringBuilder.Append("ab");
            }

            var key = builder.ToLocalizationKey();
            // 固定文字列だけなら、結果も固定文字列になる
            Assert.True(key.Fixed);
            Assert.AreEqual(stringBuilder.ToString(), key.Localize());
        }

        [Test]
        public void Combine()
        {
            var builder = new LocalizationKeyBuilder();
            builder.Append(LocalizationKey.Raw("a"));
            builder.Append(LocalizationKey.FromKey("letter"));
            builder.Append(LocalizationKey.Raw("c"));

            Assert.AreEqual("abc", builder.ToString());
            Localization.CurrentLanguage.Value = SystemLanguage.English;
            Assert.AreEqual("azc", builder.ToString());
        }
    }
}

