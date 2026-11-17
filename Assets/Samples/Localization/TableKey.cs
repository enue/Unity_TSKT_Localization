namespace TSKT
{
    public static class TableKey
    {
        public const int Foo = 0;
        public const int Fuga = 1;
        public const int Hoge = 2;
        public const int Piyo = 3;
    }

    public static class AutoLocalizationKey
    {
        /// <summary>
        /// いま{hour}
        /// </summary>
        public static LocalizationKey Foo(LocalizationKey hour)
        {
            return LocalizationKey.FromKey(TableKey.Foo)
                .Replace("{hour}", hour);
        }
        /// <summary>
        /// 礼儀が人を作る
        /// </summary>
        public static LocalizationKey Fuga => LocalizationKey.FromKey(TableKey.Fuga);
        /// <summary>
        /// 鉄は熱いうちに打て
        /// </summary>
        public static LocalizationKey Hoge => LocalizationKey.FromKey(TableKey.Hoge);
        /// <summary>
        /// いま{hour}時{minute}分です
        /// </summary>
        public static LocalizationKey Piyo(LocalizationKey hour, LocalizationKey minute)
        {
            return LocalizationKey.FromKey(TableKey.Piyo)
                .Replace(("{hour}", hour), ("{minute}", minute));
        }
    }
}
