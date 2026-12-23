namespace StreamerLifeTrue
{
    // Stable indexes shared by the authored five material palettes and their Russian UI labels.
    // These are free appearance choices, not a fictional economic transaction.
    public static class InteriorRules
    {
        public const int FinishCount = 6;
        private static readonly string[] WallNames = {
            "Исходный", "Тёплый белый", "Каменный серый", "Шалфей", "Серо-синий", "Матовый уголь"
        };
        private static readonly string[] DeskNames = {
            "Ясень", "Орех", "Дуб медовый", "Серый дуб", "Шалфей", "Матовый чёрный"
        };

        private static readonly string[] FloorNames = {
            "Натуральный дуб", "Выбеленный дуб", "Медовый дуб", "Дымчатый дуб", "Ореховая морилка", "Угольная морилка"
        };
        private static readonly string[] CeilingNames = {
            "Исходный", "Чистый белый", "Тёплая слоновая кость", "Светлый серый", "Серо-голубой", "Графит"
        };

        private static readonly string[] CurtainNames = {
            "Исходный бежевый", "Тёплый белый", "Серый лён", "Ночной синий", "Графит", "Матовый чёрный"
        };

        public static bool IsValidFinish(int index) => index >= 0 && index < FinishCount;
        public static string WallPaintName(int index) => IsValidFinish(index) ? WallNames[index] : "Недоступно";
        public static string DeskFinishName(int index) => IsValidFinish(index) ? DeskNames[index] : "Недоступно";
        public static string FloorFinishName(int index) => IsValidFinish(index) ? FloorNames[index] : "Недоступно";
        public static string CeilingPaintName(int index) => IsValidFinish(index) ? CeilingNames[index] : "Недоступно";
        public static string CurtainFinishName(int index) => IsValidFinish(index) ? CurtainNames[index] : "Недоступно";
    }
}
