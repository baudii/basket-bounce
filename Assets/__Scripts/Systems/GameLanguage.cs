using UnityEngine;

namespace BasketBounce.Systems
{
    public static class GameLanguage
    {
        public static bool IsRussian => Application.systemLanguage == SystemLanguage.Russian;

        public static string SectionName(string name)
        {
            if (!IsRussian) return name;
            return name switch
            {
                "Library" => "Библиотека",
                "Maze" => "Лабиринт",
                "Cabinet" => "Кабинет",
                "Archive" => "Архив",
                "More ... ?" => "Что дальше?",
                _ => name
            };
        }
    }
}
