namespace Kurukshetra.Core
{
    /// <summary>
    /// Holds active runtime selections shared between scenes (chosen hero, war day, chapter).
    /// </summary>
    public static class GameSession
    {
        public static HeroData SelectedHero { get; set; }
        public static string SelectedHeroId { get; set; } = "Arjuna";
        public static int SelectedWarDay { get; set; } = 1;
        public static int SelectedChapterNumber { get; set; } = 1;
        public static bool IsKauravaPath { get; set; } = false;
    }
}
