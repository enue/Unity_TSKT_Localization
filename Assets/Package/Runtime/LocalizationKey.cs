#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using R3;
using System;
using Cysharp.Text;

namespace TSKT
{
    public readonly struct LocalizationKey
    {
        readonly string? fixedValue;
        readonly Observable<string>? observable;

        static public LocalizationKey Raw(string rawString)
        {
            return new LocalizationKey(rawString, observable: null);
        }
        static public LocalizationKey CreateRaw(string rawString)
        {
            return new LocalizationKey(rawString, observable: null);
        }

        LocalizationKey(string? fixedValue, Observable<string>? observable)
        {
            this.fixedValue = fixedValue;
            this.observable = observable;
        }

        public LocalizationKey(Observable<string> observable)
        {
            fixedValue = null;
            this.observable = observable;
        }
        [Obsolete("user FromKey")]
        public LocalizationKey(string key)
        {
            if (Localization.CurrentLanguage.IsCompletedOrDisposed)
            {
                fixedValue = Localization.Get(key);
                observable = null;
            }
            else
            {
                fixedValue = null;
                observable = Localization.CurrentLanguage.Select(key, static (_, _key) => Localization.Get(_, _key));
            }
        }
        public static LocalizationKey FromKey(string key)
        {
            if (Localization.CurrentLanguage.IsCompletedOrDisposed)
            {
                return Raw(Localization.Get(key));
            }
            else
            {
                return new(Localization.CurrentLanguage.Select(key, static (_, _key) => Localization.Get(_, _key)));
            }
        }

        public static LocalizationKey FromKey(int index)
        {
            if (Localization.CurrentLanguage.IsCompletedOrDisposed)
            {
                return Raw(Localization.Get(index));
            }
            else
            {
                return new(Localization.CurrentLanguage.Select(index, static (_, _index) => Localization.Get(_index)));
            }
        }

        public readonly LocalizationKey SmartReplace(string key, string value)
        {
            return SmartReplace(key, CreateRaw(value));
        }

        public readonly LocalizationKey SmartReplace(string key, LocalizationKey value)
        {
            // 検索用の文字列は評価のたびに作らず、ここで一度だけ作る
            var ordinalKey = $"{{{key}:ordinal}}";
            var pluralKey = $"{{{key}:plural:";

            if (Fixed && value.Fixed)
            {
                var text = DoReplace(Localize(), key, ordinalKey, pluralKey, value.Localize());
                return CreateRaw(text);
            }
            if (Fixed)
            {
                var observable = value.observable!.Select((origin: Localize(), key, ordinalKey, pluralKey),
                    static (_, _states) => DoReplace(_states.origin, _states.key, _states.ordinalKey, _states.pluralKey, _));
                return new LocalizationKey(observable);
            }
            if (value.Fixed)
            {
                var observable = this.observable!.Select((key, ordinalKey, pluralKey, value: value.Localize()),
                    static (_, _states) => DoReplace(_, _states.key, _states.ordinalKey, _states.pluralKey, _states.value));
                return new LocalizationKey(observable);
            }
            {
                var observable = this.observable!
                    .CombineLatest(value.observable!, (_origin, _value) => DoReplace(_origin, key, ordinalKey, pluralKey, _value));
                return new LocalizationKey(observable);
            }

            static string DoReplace(string origin, string key, string ordinalKey, string pluralKey, string _value)
            {
                // {{key}:ordinal}
                {
                    if (origin.Contains(ordinalKey))
                    {
                        return origin.Replace(ordinalKey, Localization.ToOrdinal(_value));
                    }
                }
                // {{key}:plural:an apple|_ apples}
                {
                    var index = origin.IndexOf(pluralKey, StringComparison.Ordinal);
                    if (index != -1)
                    {
                        var first = index + pluralKey.Length;
                        var second = origin.IndexOf('|', first) + 1;
                        if (second != 0)
                        {
                            var closing = origin.IndexOf('}', second + 1);
                            if (closing != -1)
                            {
                                using var newValue = ZString.CreateStringBuilder();
                                if (_value == "1")
                                {
                                    newValue.Append(origin.AsSpan(first, second - first - 1));
                                }
                                else
                                {
                                    newValue.Append(origin.AsSpan(second, closing - second));
                                }
                                newValue.Replace("_", _value);

                                using var originBuilder = ZString.CreateStringBuilder();
                                originBuilder.Append(origin);
                                originBuilder.Remove(index, closing - index + 1);
                                originBuilder.Insert(index, newValue.AsSpan(), 1);
                                return originBuilder.ToString();
                            }
                        }
                    }
                }
                return origin.Replace(key, _value);

            }
        }

        readonly public LocalizationKey Replace(string key, string value)
        {
            if (Fixed)
            {
                var text = Localize().Replace(key, value);
                return CreateRaw(text);
            }

            return new LocalizationKey(observable!.Select((key, value), static (_, states) => _.Replace(states.key, states.value)));
        }

        public readonly LocalizationKey Replace(params (string key, string value)[] args)
        {
            if (Fixed)
            {
                using var builder = ZString.CreateStringBuilder();
                builder.Append(Localize());
                foreach (var (key, value) in args)
                {
                    builder.Replace(key, value);
                }
                return CreateRaw(builder.ToString());
            }

            var observable = this.observable!
                .Select(args, static (_, _args) =>
                {
                    using var builder = ZString.CreateStringBuilder();
                    builder.Append(_);
                    foreach (var (key, value) in _args)
                    {
                        builder.Replace(key, value);
                    }
                    return builder.ToString();
                });
            return new LocalizationKey(observable);
        }

        public readonly LocalizationKey Replace(string key, LocalizationKey value)
        {
            if (value.Fixed)
            {
                return Replace(key, value.Localize());
            }
            else if (Fixed)
            {
                var origin = Localize();
                var observable = value.observable!
                    .Select((key, origin), static (_, _states) => _states.origin.Replace(_states.key, _));
                return new LocalizationKey(observable);
            }
            else
            {
                var observable = this.observable!.CombineLatest(value.observable!, (_a, _b) =>
                {
                    return _a.Replace(key, _b);
                });
                return new LocalizationKey(observable);
            }
        }

        public readonly LocalizationKey Replace(params (string key, LocalizationKey value)[] args)
        {
            if (Fixed)
            {
                using var origin = ZString.CreateStringBuilder();
                origin.Append(Localize());
                var fixedCount = 0;
                for (int i = 0; i < args.Length; ++i)
                {
                    if (args[i].value.Fixed)
                    {
                        origin.Replace(args[i].key, args[i].value.Localize());
                    }
                    else
                    {
                        break;
                    }
                    ++fixedCount;
                }
                (string key, LocalizationKey value)[] replacers;

                if (fixedCount == args.Length)
                {
                    return CreateRaw(origin.ToString());
                }
                else if (fixedCount == 0)
                {
                    replacers = args;
                }
                else
                {
                    replacers = args.Skip(fixedCount).ToArray();
                }

                var observable = Observable.CombineLatest(replacers.Select(static _ => _.value.ToObservable()))
                    .Select((origin: origin.ToString(), replacers), static (_, _states) =>
                {
                    using var result = ZString.CreateStringBuilder();
                    result.Append(_states.origin);
                    var index = 0;
                    foreach (var it in _)
                    {
                        result.Replace(_states.replacers[index].key, it);
                        ++index;
                    }
                    return result.ToString();
                });
                return new LocalizationKey(observable);
            }
            else
            {
                var replacers = args;
                var properties = new List<Observable<string>>(replacers.Length + 1)
                {
                    ToObservable()
                };
                foreach (var (key, value) in replacers)
                {
                    properties.Add(value.ToObservable());
                }
                var observable = Observable.CombineLatest(properties).Select(replacers, static (_, _replacers) =>
                {
                    using var result = ZString.CreateStringBuilder();
                    result.Append(_[0]);
                    for (int i = 1; i < _.Length; ++i)
                    {
                        result.Replace(_replacers[i - 1].key, _[i]);
                    }
                    return result.ToString();
                });
                return new LocalizationKey(observable);
            }
        }
        public readonly LocalizationKey Replace(char oldChar, char newChar)
        {
            if (Fixed)
            {
                var text = Localize().Replace(oldChar, newChar);
                return CreateRaw(text);
            }

            return new LocalizationKey(observable!.Select((oldChar, newChar), static (_, _states) => _.Replace(_states.oldChar, _states.newChar)));
        }
        readonly public LocalizationKey Concat(LocalizationKey right)
        {
            if (Fixed && right.Fixed)
            {
                return CreateRaw(ZString.Concat(Localize(), right.Localize()));
            }
            else if (Fixed)
            {
                var left = Localize();
                var observable = right.observable!.Select(left, static (_, _left) => ZString.Concat(_left, _));
                return new LocalizationKey(observable);
            }
            else if (right.Fixed)
            {
                var _right = right.Localize();
                var observable = this.observable!.Select(_right, static (_, right) => ZString.Concat(_, right));
                return new LocalizationKey(observable);
            }
            else
            {
                var observable = this.observable!.CombineLatest(right.observable!, (_left, _right) => ZString.Concat(_left, _right));
                return new LocalizationKey(observable);
            }
        }
        public readonly LocalizationKey Concat(params LocalizationKey[] values)
        {
            var items = new List<LocalizationKey>
            {
                this
            };

            foreach (var it in values)
            {
                if (it.Fixed)
                {
                    var last = items[^1];
                    if (last.Fixed)
                    {
                        items[^1] = last.Concat(it);
                    }
                    else
                    {
                        items.Add(it);
                    }
                }
                else
                {
                    items.Add(it);
                }
            }

            if (items.Count == 1)
            {
                return items[0];
            }

            var observable = Observable.CombineLatest(items.Select(static _ => _.ToObservable()))
                .Select(static _ =>
                {
                    using var builder = ZString.CreateStringBuilder();
                    foreach (var it in _)
                    {
                        builder.Append(it);
                    }
                    return builder.ToString();
                });
            return new LocalizationKey(observable);
        }

        public readonly LocalizationKey Trim()
        {
            if (Fixed)
            {
                var result = Localize().Trim();
                return CreateRaw(result);
            }
            else
            {
                var observable = this.observable!.Select(_ => _.Trim());
                return new LocalizationKey(observable);
            }
        }
        public readonly LocalizationKey TrimStart()
        {
            if (Fixed)
            {
                var result = Localize().TrimStart();
                return CreateRaw(result);
            }
            else
            {
                var observable = this.observable!.Select(_ => _.TrimStart());
                return new LocalizationKey(observable);
            }
        }
        public readonly LocalizationKey TrimEnd()
        {
            if (Fixed)
            {
                var result = Localize().TrimEnd();
                return CreateRaw(result);
            }
            else
            {
                var observable = this.observable!.Select(_ => _.TrimEnd());
                return new LocalizationKey(observable);
            }
        }

        public readonly string Localize()
        {
            if (observable != null)
            {
                // ReadOnlyReactivePropertyを経由せず、購読時に同期で流れてくる値だけを受け取る
                var observer = new LatestValueObserver();
                using (observable.Subscribe(observer))
                {
                    return observer.value ?? "";
                }
            }

            return fixedValue ?? "";
        }

        public override readonly string ToString()
        {
            return Localize();
        }

        sealed class LatestValueObserver : Observer<string>
        {
            public string? value;

            protected override void OnNextCore(string value)
            {
                this.value = value;
            }

            protected override void OnErrorResumeCore(Exception error)
            {
                ObservableSystem.GetUnhandledExceptionHandler().Invoke(error);
            }

            protected override void OnCompletedCore(Result result)
            {
                if (result.IsFailure)
                {
                    ObservableSystem.GetUnhandledExceptionHandler().Invoke(result.Exception);
                }
            }
        }

        public readonly bool Empty
        {
            get
            {
                return observable == null && string.IsNullOrEmpty(fixedValue);
            }
        }

        public bool Fixed => observable == null;

        public Observable<string> ToObservable()
        {
            if (observable != null)
            {
                return observable;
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
        static public LocalizationKey Join(in LocalizationKey separator, IEnumerable<LocalizationKey> values)
        {
            var builder = new LocalizationKeyBuilder();
            var index = 0;
            foreach (var it in values)
            {
                if (index > 0)
                {
                    builder.Append(separator);
                }
                builder.Append(it);
                ++index;
            }
            return builder.ToLocalizationKey();
        }
        static public LocalizationKey Join(in LocalizationKey separator, params LocalizationKey[] values)
        {
            var builder = new LocalizationKeyBuilder();
            var index = 0;
            foreach (var it in values)
            {
                if (index > 0)
                {
                    builder.Append(separator);
                }
                builder.Append(it);
                ++index;
            }
            return builder.ToLocalizationKey();
        }
    }
}
