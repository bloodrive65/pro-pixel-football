using System;
using System.Collections.Generic;

namespace ProPixelFootball
{
    // Plain data saved to JSON. Keep fields public and simple so saves stay readable
    // and can be exported to CSV / edited in a spreadsheet later.

    [Serializable]
    public class League
    {
        public int Version = 1;
        public string Name = "Pro Pixel Football League";
        public string ChampionshipName = "Pro Pixel Championship";
        public int Season = 2027;
        public int Seed;
        public int NextPlayerId = 1;
        public string[] ConferenceNames = { "Iron Conference", "Gold Conference" };
        public string[] DivisionNames = { "East", "North", "South", "West" };
        public string UserTeamId = "";
        public string LastSaved = "";
        public List<Team> Teams = new List<Team>();

        public Team FindTeam(string id) => Teams.Find(t => t.Id == id);
    }

    [Serializable]
    public class Team
    {
        public string Id;            // abbreviation, e.g. "BOS"
        public string City;
        public string Nickname;
        public int Conference;       // 0 or 1
        public int Division;         // 0..3
        public string PrimaryColor;  // hex "#RRGGBB"
        public string SecondaryColor;
        public string TrimColor;
        public Coach HeadCoach = new Coach();
        public Coach OffensiveCoordinator = new Coach();
        public Coach DefensiveCoordinator = new Coach();
        public Mascot Mascot = new Mascot();
        public List<Player> Roster = new List<Player>();

        public int Wins, Losses, Ties;   // current season record

        public string FullName => City + " " + Nickname;

        /// <summary>"3-1", or "3-1-1" when there are ties.</summary>
        public string Record => Ties > 0 ? Wins + "-" + Losses + "-" + Ties : Wins + "-" + Losses;

        static readonly string[] OffensePositions = { "QB", "RB", "WR", "TE", "OL" };
        static readonly string[] DefensePositions = { "DL", "LB", "CB", "S" };
        static readonly string[] SpecialPositions = { "K", "P" };

        /// <summary>Average of the best players at each spot of a typical starting lineup.</summary>
        public int TeamOverall() => StarterAverage(null);
        public int OffenseOverall() => StarterAverage(OffensePositions);
        public int DefenseOverall() => StarterAverage(DefensePositions);
        public int SpecialOverall() => StarterAverage(SpecialPositions);

        int StarterAverage(string[] positions)
        {
            if (Roster == null || Roster.Count == 0) return 0;
            int sum = 0, n = 0;
            foreach (var slot in Positions.StarterSlots)
            {
                if (positions != null && Array.IndexOf(positions, slot.Key) < 0) continue;
                var list = Roster.FindAll(p => p.Position == slot.Key);
                list.Sort((a, b) => b.Overall.CompareTo(a.Overall));
                for (int i = 0; i < slot.Value && i < list.Count; i++) { sum += list[i].Overall; n++; }
            }
            return n == 0 ? 0 : sum / n;
        }

        /// <summary>The highest rated player on the roster (or at one position).</summary>
        public Player BestPlayer(string position = null)
        {
            Player best = null;
            if (Roster == null) return null;
            foreach (var p in Roster)
            {
                if (position != null && p.Position != position) continue;
                if (best == null || p.Overall > best.Overall) best = p;
            }
            return best;
        }
    }

    [Serializable]
    public class Player
    {
        public int Id;
        public string FirstName;
        public string LastName;
        public string Position;      // QB, RB, WR, TE, OL, DL, LB, CB, S, K, P, LS
        public int Number;
        public int Age;
        public int HeightInches;
        public int WeightLbs;
        public int Overall;
        public int Speed, Strength, Agility, Awareness, ThrowPower, ThrowAccuracy, Catching, Carrying, Blocking, Tackling, Coverage, KickPower, KickAccuracy;
        public int SkinTone;         // index into the art palette
        public int AppearanceSeed;   // drives the randomized look (hair, build, etc.)

        public string FullName => FirstName + " " + LastName;
        /// <summary>"D. HUDSON" style name for tables and name tags.</summary>
        public string ShortName => (string.IsNullOrEmpty(FirstName) ? "" : FirstName.Substring(0, 1) + ". ") + LastName;
        public string Height => (HeightInches / 12) + "'" + (HeightInches % 12) + "\"";
    }

    [Serializable]
    public class Coach
    {
        public string FirstName;
        public string LastName;
        public string Role;          // Head Coach, Offensive Coordinator, Defensive Coordinator
        public int Age;
        public string Style;         // e.g. "Balanced", "Air Raid", "Ground and Pound", "Blitz Heavy"
        public int SkinTone;
        public int AppearanceSeed;
        public string FullName => FirstName + " " + LastName;
    }

    [Serializable]
    public class Mascot
    {
        public string Name;
        public int AppearanceSeed;
    }

    public static class Positions
    {
        /// <summary>53-man roster: how many of each position a team carries.</summary>
        public static readonly KeyValuePair<string, int>[] RosterCounts =
        {
            new KeyValuePair<string, int>("QB", 3), new KeyValuePair<string, int>("RB", 4),
            new KeyValuePair<string, int>("WR", 6), new KeyValuePair<string, int>("TE", 3),
            new KeyValuePair<string, int>("OL", 9), new KeyValuePair<string, int>("DL", 9),
            new KeyValuePair<string, int>("LB", 6), new KeyValuePair<string, int>("CB", 6),
            new KeyValuePair<string, int>("S", 4),  new KeyValuePair<string, int>("K", 1),
            new KeyValuePair<string, int>("P", 1),  new KeyValuePair<string, int>("LS", 1),
        };

        /// <summary>Typical starters per position (used for the team rating).</summary>
        public static readonly KeyValuePair<string, int>[] StarterSlots =
        {
            new KeyValuePair<string, int>("QB", 1), new KeyValuePair<string, int>("RB", 1),
            new KeyValuePair<string, int>("WR", 3), new KeyValuePair<string, int>("TE", 1),
            new KeyValuePair<string, int>("OL", 5), new KeyValuePair<string, int>("DL", 4),
            new KeyValuePair<string, int>("LB", 3), new KeyValuePair<string, int>("CB", 2),
            new KeyValuePair<string, int>("S", 2),  new KeyValuePair<string, int>("K", 1),
            new KeyValuePair<string, int>("P", 1),
        };

        public static int Order(string pos)
        {
            for (int i = 0; i < RosterCounts.Length; i++) if (RosterCounts[i].Key == pos) return i;
            return 99;
        }
    }
}
