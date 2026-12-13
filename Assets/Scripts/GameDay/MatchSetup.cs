using System;

namespace ProPixelFootball
{
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Field = "PracticeField";
    }

    /// <summary>
    /// The game that is about to be played or is being played. Set by the team select screen,
    /// read by the loading screen and everything on the field. Not active = practice mode.
    /// </summary>
    public static class MatchSetup
    {
        public static bool Active;
        public static Team Home, Away;
        public static bool UserIsHome;
        public static string Stadium = "", WeatherLine = "", Weather = "Clear", KickoffTime = "1:00 PM";
        public static int Temperature = 68, WindMph = 4;
        public static int Seed;

        // filled in by the coin toss
        public static string CoinTossWinnerId = "";
        public static bool HomeReceivesOpeningKick;
        public static bool WinnerDeferred;

        public static Team UserTeam => UserIsHome ? Home : Away;
        public static Team CpuTeam => UserIsHome ? Away : Home;

        public static void Begin(Team away, Team home, bool userIsHome)
        {
            Away = away; Home = home; UserIsHome = userIsHome;
            Seed = Environment.TickCount;
            var rng = new Random(Seed);

            Stadium = StadiumName(home);
            string[] times = { "12:00 PM", "1:00 PM", "3:25 PM", "7:15 PM" };
            KickoffTime = times[rng.Next(times.Length)];
            string[] skies = { "Clear", "Clear", "Clear", "Partly Cloudy", "Partly Cloudy", "Overcast", "Light Rain", "Snow" };
            Weather = skies[rng.Next(skies.Length)];
            Temperature = Weather == "Snow" ? rng.Next(18, 33) : Weather == "Light Rain" ? rng.Next(44, 66) : rng.Next(48, 86);
            WindMph = rng.Next(0, 15);
            WeatherLine = KickoffTime + "  -  " + Weather + ", " + Temperature + " F  -  Wind " + WindMph + " mph";

            CoinTossWinnerId = ""; HomeReceivesOpeningKick = false; WinnerDeferred = false;
            Active = true;
        }

        public static void End()
        {
            Active = false;
            Home = Away = null;
            CoinTossWinnerId = "";
        }

        /// <summary>The same team always gets the same stadium name.</summary>
        public static string StadiumName(Team home)
        {
            if (home == null) return "Practice Facility";
            int h = StableHash(home.Id);
            switch (h % 5)
            {
                case 0: return home.City + " Stadium";
                case 1: return home.Nickname + " Field";
                case 2: return home.City + " Coliseum";
                case 3: return home.City + " Memorial Field";
                default: return home.Nickname + " Park";
            }
        }

        /// <summary>A hash that is the same on every run (string.GetHashCode is not).</summary>
        public static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                if (s != null) for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
                return (int)(h & 0x7fffffff);
            }
        }
    }
}
