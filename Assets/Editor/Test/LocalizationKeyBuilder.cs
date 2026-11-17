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

