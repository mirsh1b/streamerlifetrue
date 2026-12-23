namespace StreamerLifeTrue
{
    // Stable indexes shared by the authored wall/desk palettes and their Russian UI labels.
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

        public static bool IsValidFinish(int index) => index >= 0 && index < FinishCount;
        public static string WallPaintName(int index) => IsValidFinish(index) ? WallNames[index] : "Недоступно";
        public static string DeskFinishName(int index) => IsValidFinish(index) ? DeskNames[index] : "Недоступно";
    }
}
