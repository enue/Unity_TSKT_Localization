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
        [Test]
        public void Replace()
        {
            var hoge = LocalizationKey.CreateRaw("hogehoge");
            var fuga = hoge.Replace(("hoge", "fuga"));
            var piyo = fuga.Replace(("fuga", "piyo"));

            Assert.AreEqual("fugafuga", fuga.Localize());
            Assert.AreEqual("piyopiyo", piyo.Localize());
        }

        [Test]
        public void ReplaceObservable()
        {
            using var source = new ReactiveProperty<string>("hogehoge");
            var key = new LocalizationKey(source).Replace(("hoge", "fuga"), ("fuga", "piyo"));

            Assert.False(key.Fixed);
            Assert.AreEqual("piyopiyo", key.Localize());

            source.Value = "hoge";
            Assert.AreEqual("piyo", key.Localize());
        }

        [Test]
        public void ReplaceKeysObservable()
        {
            using var source = new ReactiveProperty<string>("{a}-{b}");
            using var b = new ReactiveProperty<string>("2");
            var key = new LocalizationKey(source).Replace(
                ("{a}", LocalizationKey.CreateRaw("1")),
                ("{b}", new LocalizationKey(b)));

            Assert.AreEqual("1-2", key.Localize());

            b.Value = "3";
            Assert.AreEqual("1-3", key.Localize());

            source.Value = "{b}+{a}";
            Assert.AreEqual("3+1", key.Localize());
        }

        [Test]
        public void SmartReplaceObservable()
        {
            const string plural = "{{value}:plural:an apple|_ apples}";
            using var source = new ReactiveProperty<string>(plural);
            using var value = new ReactiveProperty<string>("1");

            // 両方が変化する
            var both = new LocalizationKey(source).SmartReplace("{value}", new LocalizationKey(value));
            // 原文だけが変化する
            var originOnly = new LocalizationKey(source).SmartReplace("{value}", "2");
            // 値だけが変化する
            var valueOnly = LocalizationKey.CreateRaw(plural).SmartReplace("{value}", new LocalizationKey(value));

            Assert.AreEqual("an apple", both.Localize());
            Assert.AreEqual("2 apples", originOnly.Localize());
            Assert.AreEqual("an apple", valueOnly.Localize());

            value.Value = "3";
            Assert.AreEqual("3 apples", both.Localize());
            Assert.AreEqual("3 apples", valueOnly.Localize());

            source.Value = "{{value}:ordinal}";
            Assert.AreEqual("3rd", both.Localize());
            Assert.AreEqual("2nd", originOnly.Localize());

            source.Value = "{value}";
            Assert.AreEqual("3", both.Localize());
        }

        [Test]
        public void ToStringReturnsLocalizedText()
        {
            var raw = LocalizationKey.CreateRaw("hoge");
            Assert.AreEqual("hoge", raw.ToString());
            Assert.AreEqual("[hoge]", $"[{raw}]");

            using var source = new ReactiveProperty<string>("fuga");
            var observable = new LocalizationKey(source);
            Assert.AreEqual("fuga", observable.ToString());

            source.Value = "piyo";
            Assert.AreEqual("piyo", observable.ToString());

            Assert.AreEqual("", default(LocalizationKey).ToString());
        }

        [Test]
        public void Fixed()
        {
            Assert.True(LocalizationKey.CreateRaw("hoge").Fixed);
            Assert.False(LocalizationKey.FromKey("hoge").Fixed);
            Assert.False(LocalizationKey.FromKey(0).Fixed);
            Assert.True(LocalizationKey.CreateRaw("hoge").Replace(("hoge", "piyo")).Fixed);
            Assert.False(LocalizationKey.CreateRaw("hoge").Replace(("hoge", LocalizationKey.FromKey("k"))).Fixed);
            Assert.True(LocalizationKey.CreateRaw("hoge").Replace(("hoge", LocalizationKey.CreateRaw("piyo"))).Fixed);
        }

        [Test]
        public void Concat()
        {
            var left = LocalizationKey.CreateRaw("hoge");
            var right = LocalizationKey.CreateRaw("fuga");
            var hogefuga = left.Concat(right);
            Assert.AreEqual("hogefuga", hogefuga.Localize());
        }

        [Test]
        public void Join()
        {
            var key = LocalizationKey.Join(
                LocalizationKey.CreateRaw(", "),
                LocalizationKey.CreateRaw("hoge"),
                LocalizationKey.CreateRaw("fuga"),
                LocalizationKey.CreateRaw("piyo"));
            Assert.AreEqual("hoge, fuga, piyo", key.Localize());
        }

        [Test]
        [TestCase("{value}", "{value}", "hogehoge", "hogehoge")]
        [TestCase("{{value}:ordinal}", "{value}", "1", "1st")]
        [TestCase("{{value}:ordinal}", "{value}", "2", "2nd")]
        [TestCase("{{value}:ordinal}", "{value}", "3", "3rd")]
        [TestCase("{{value}:ordinal}", "{value}", "4", "4th")]
        [TestCase("{{value}:ordinal}", "{value}", "11", "11th")]
        [TestCase("{{value}:ordinal}", "{value}", "12", "12th")]
        [TestCase("{{value}:ordinal}", "{value}", "13", "13th")]
        [TestCase("{{value}:ordinal}", "{value}", "21", "21st")]
        [TestCase("{{value}:ordinal}", "{value}", "22", "22nd")]
        [TestCase("{{value}:ordinal}", "{value}", "23", "23rd")]
        [TestCase("fuga {{value}:ordinal} piyo", "{value}", "23", "fuga 23rd piyo")]
        [TestCase("{{value}:plural:an apple|_ apples}", "{value}", "1", "an apple")]
        [TestCase("{{value}:plural:an apple|_ apples}", "{value}", "461", "461 apples")]
        [TestCase("hoge {{value}:plural:an apple|_ apples} fuga", "{value}", "461", "hoge 461 apples fuga")]
        public void SmartReplace(string original, string key, string replacer, string expected)
        {
            var text = LocalizationKey.CreateRaw(original)
                .SmartReplace(key, LocalizationKey.CreateRaw(replacer));
            Assert.AreEqual(expected, text.Localize());
        }
    }
}

