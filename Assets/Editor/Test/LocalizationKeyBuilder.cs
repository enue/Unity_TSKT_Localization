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
        public void PrependToObservable()
        {
            var builder = new LocalizationKeyBuilder();
            using var source = new ReactiveProperty<string>("b");
            builder.Append(new LocalizationKey(source));
            builder.Append(LocalizationKey.Raw("c"));
            builder.Prepend(LocalizationKey.Raw("a"));

            Assert.AreEqual("abc", builder.ToString());
            source.Value = "z";
            Assert.AreEqual("azc", builder.ToString());
        }

        [Test]
        public void Combine()
        {
            var builder = new LocalizationKeyBuilder();
            builder.Append(LocalizationKey.Raw("a"));
            using var source = new ReactiveProperty<string>("b");
            builder.Append(new LocalizationKey(source));
            builder.Append(LocalizationKey.Raw("c"));

            Assert.AreEqual("abc", builder.ToString());
            source.Value = "z";
            Assert.AreEqual("azc", builder.ToString());
        }
    }
}

