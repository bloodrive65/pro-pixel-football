using System;
using System.Collections.Generic;

namespace ProPixelFootball
{
    /// <summary>
    /// Creates the default league: 32 fictional teams (2 conferences x 4 divisions x 4 teams),
    /// each with a randomized 53-man roster, 3 coaches and a mascot. Everything can be
    /// re-randomized later from the menus (never during a game).
    /// All team names are original. Cities are real places; nicknames are made up.
    /// </summary>
    public static class LeagueGenerator
    {
        // City, Nickname, Id, primary, secondary, trim. Order = conference, then division (4 per division).
        static readonly string[][] DefaultTeams =
        {
            // Iron Conference
            new[]{"Boston","Harbormen","BOS","#1F3A68","#C8A24A","#FFFFFF"},
            new[]{"New York","Skyliners","NYS","#2B2D42","#3FA7D6","#FFFFFF"},
            new[]{"Philadelphia","Founders","PHI","#6B1E2E","#E3B23C","#FFFFFF"},
            new[]{"Baltimore","Ironclads","BAL","#3D3D45","#B33A3A","#E6E6E6"},
            new[]{"Pittsburgh","Forgemen","PIT","#1C1C1C","#F2A900","#FFFFFF"},
            new[]{"Cleveland","Riveters","CLE","#7A3B1E","#F28C28","#FFFFFF"},
            new[]{"Detroit","Gearheads","DET","#4A5A6A","#9DC3E6","#FFFFFF"},
            new[]{"Chicago","Blizzard","CHI","#14325C","#A9D6F5","#FFFFFF"},
            new[]{"Atlanta","Firebirds","ATL","#A4161A","#FF7B00","#1C1C1C"},
            new[]{"Nashville","Outlaws","NAS","#2F2F2F","#C9A227","#FFFFFF"},
            new[]{"Miami","Barracudas","MIA","#00A6A6","#F76C5E","#FFFFFF"},
            new[]{"Tampa Bay","Tarpons","TB","#0B6E4F","#C0C0C0","#FFFFFF"},
            new[]{"Houston","Wildcatters","HOU","#0D3B66","#EE964B","#FFFFFF"},
            new[]{"Dallas","Stallions","DAL","#3A0CA3","#F7F7F7","#B5B5B5"},
            new[]{"San Antonio","Bandits","SA","#111111","#8D99AE","#FFFFFF"},
            new[]{"Oklahoma City","Twisters","OKC","#5E548E","#F4D35E","#FFFFFF"},
            // Gold Conference
            new[]{"Washington","Sentinels","WAS","#22333B","#C6AC8F","#FFFFFF"},
            new[]{"Charlotte","Monarchs","CHA","#4B2E83","#00B2A9","#FFFFFF"},
            new[]{"Raleigh","Oaks","RAL","#2D6A4F","#B7E4C7","#FFFFFF"},
            new[]{"Jacksonville","Breakers","JAX","#023E8A","#90E0EF","#FFFFFF"},
            new[]{"Minneapolis","Frost","MIN","#1B4965","#CAE9FF","#FFFFFF"},
            new[]{"Milwaukee","Grizzlies","MIL","#5C3D2E","#E0C097","#FFFFFF"},
            new[]{"St. Louis","Archers","STL","#9B2226","#E9D8A6","#FFFFFF"},
            new[]{"Indianapolis","Racers","IND","#0A0A0A","#E63946","#FFFFFF"},
            new[]{"New Orleans","Krewe","NO","#5A189A","#FFD60A","#2DC653"},
            new[]{"Memphis","Blues","MEM","#003F88","#FDC500","#FFFFFF"},
            new[]{"Birmingham","Smelters","BIR","#6C584C","#FF6D00","#FFFFFF"},
            new[]{"Louisville","Thoroughbreds","LOU","#370617","#D4A373","#FFFFFF"},
            new[]{"Los Angeles","Comets","LA","#14213D","#FCA311","#FFFFFF"},
            new[]{"San Francisco","Fog","SF","#495057","#ADB5BD","#F8F9FA"},
            new[]{"Seattle","Evergreens","SEA","#081C15","#52B788","#FFFFFF"},
            new[]{"Denver","Summit","DEN","#3C096C","#FF9E00","#FFFFFF"},
        };

        static readonly string[] FirstNames =
        {
            "Aaron","Adrian","Alex","Andre","Anthony","Austin","Avery","Bennett","Blake","Bo","Brady","Brandon","Brent","Brock",
            "Bryce","Caleb","Calvin","Cameron","Carter","Chase","Chris","Cody","Colby","Cole","Colton","Connor","Corey","Curtis",
            "Dakota","Dalton","Damon","Dante","Darius","Darnell","Davis","Dawson","Deandre","Dee","Demetrius","Derek","Desmond",
            "Devin","Dion","Dominic","Donovan","Drew","Dylan","Eli","Elijah","Emmett","Eric","Ethan","Evan","Felix","Garrett",
            "Grant","Gus","Hank","Hayden","Hunter","Isaac","Isaiah","Jace","Jackson","Jalen","Jamal","James","Jared","Jason",
            "Javon","Jay","Jaylen","Jerome","Jesse","Joel","Jordan","Josh","Julian","Justin","Kade","Keenan","Keith","Kendall",
            "Kevin","Khalil","Kyle","Lamar","Lance","Landon","Levi","Logan","Lucas","Luke","Malik","Marcus","Mario","Mason",
            "Matt","Maurice","Max","Micah","Miles","Nate","Nico","Noah","Omar","Owen","Parker","Quinn","Reggie","Rex","Ricky",
            "Riley","Rodney","Roman","Ross","Ryan","Sam","Seth","Shane","Silas","Spencer","Terrell","Terry","Trent","Trevor",
            "Tristan","Troy","Tyler","Tyrone","Victor","Wade","Walker","Wes","Will","Xavier","Zach","Zane"
        };

        static readonly string[] LastNames =
        {
            "Adams","Allen","Alvarez","Archer","Bailey","Baker","Banks","Barnes","Bell","Bishop","Blackwell","Boone","Bowers",
            "Bradley","Brooks","Bryant","Burke","Burns","Butler","Caldwell","Carroll","Carson","Carter","Castillo","Chandler",
            "Chapman","Clark","Cobb","Coleman","Collins","Cooper","Crawford","Cross","Cruz","Curry","Daniels","Davidson","Dawson",
            "Dean","Dixon","Douglas","Drake","Duncan","Edwards","Ellis","Evans","Ferguson","Fields","Fisher","Fleming","Fletcher",
            "Flowers","Ford","Foster","Fowler","Franklin","Freeman","Gaines","Garner","Gibson","Gilbert","Glover","Graham","Grant",
            "Graves","Gray","Greene","Griffin","Hale","Hall","Hamilton","Harper","Harris","Hawkins","Hayes","Henderson","Hicks",
            "Holland","Holmes","Hopkins","Howard","Hudson","Hughes","Hunt","Jackson","James","Jenkins","Jennings","Johnson","Jordan",
            "Keller","Kelly","Kennedy","Knight","Lane","Lawson","Lewis","Lindsey","Little","Lowe","Lucas","Lyons","Mack","Malone",
            "Manning","Marsh","Martin","Mason","Matthews","Maxwell","McBride","McCoy","McDaniel","Meyers","Miles","Miller","Mills",
            "Mitchell","Moore","Morgan","Morris","Moss","Murphy","Murray","Nash","Nelson","Newton","Nichols","Norris","Owens",
            "Palmer","Parker","Patterson","Payne","Pearson","Perkins","Perry","Peterson","Phillips","Pierce","Porter","Powell",
            "Price","Quinn","Ramsey","Ray","Reed","Reyes","Rhodes","Rice","Richards","Riley","Rivers","Roberts","Robinson","Rogers",
            "Ross","Russell","Sanders","Santos","Shaw","Simmons","Sims","Slater","Smith","Stanley","Steele","Stevens","Stone",
            "Sullivan","Sutton","Tate","Taylor","Thomas","Thornton","Tucker","Turner","Vaughn","Wade","Walker","Wallace","Walsh",
            "Ward","Warren","Watkins","Watson","Webb","Wells","West","Wheeler","White","Wilkins","Williams","Wilson","Woods",
            "Wright","Young"
        };

        static readonly string[] CoachStyles = { "Balanced", "Air Raid", "Ground and Pound", "West Coast", "Spread", "Blitz Heavy", "Bend Don't Break", "Aggressive" };
        static readonly string[] MascotPrefixes = { "Big", "Sir", "Captain", "Rowdy", "Lil'", "Mighty", "Professor", "Old", "Sergeant", "Lucky" };

        // Rating order used below.
        enum R { Speed, Strength, Agility, Awareness, ThrowPower, ThrowAccuracy, Catching, Carrying, Blocking, Tackling, Coverage, KickPower, KickAccuracy, Count }

        struct Archetype
        {
            public int MinH, MaxH, MinW, MaxW, MinNum, MaxNum, AltMinNum, AltMaxNum;
            public (R r, float w)[] Focus;
        }

        static readonly Dictionary<string, Archetype> Archetypes = new Dictionary<string, Archetype>
        {
            {"QB", new Archetype{MinH=73,MaxH=78,MinW=210,MaxW=245,MinNum=1,MaxNum=19,Focus=new[]{(R.ThrowAccuracy,.4f),(R.ThrowPower,.3f),(R.Awareness,.2f),(R.Speed,.1f)}}},
            {"RB", new Archetype{MinH=68,MaxH=73,MinW=195,MaxW=230,MinNum=20,MaxNum=49,AltMinNum=1,AltMaxNum=19,Focus=new[]{(R.Speed,.3f),(R.Agility,.25f),(R.Carrying,.25f),(R.Strength,.1f),(R.Catching,.1f)}}},
            {"WR", new Archetype{MinH=69,MaxH=77,MinW=175,MaxW=220,MinNum=80,MaxNum=89,AltMinNum=1,AltMaxNum=19,Focus=new[]{(R.Speed,.35f),(R.Catching,.35f),(R.Agility,.2f),(R.Awareness,.1f)}}},
            {"TE", new Archetype{MinH=75,MaxH=79,MinW=240,MaxW=265,MinNum=80,MaxNum=89,AltMinNum=40,AltMaxNum=49,Focus=new[]{(R.Catching,.3f),(R.Blocking,.3f),(R.Strength,.2f),(R.Speed,.2f)}}},
            {"OL", new Archetype{MinH=75,MaxH=80,MinW=300,MaxW=340,MinNum=60,MaxNum=79,AltMinNum=50,AltMaxNum=59,Focus=new[]{(R.Blocking,.5f),(R.Strength,.35f),(R.Awareness,.15f)}}},
            {"DL", new Archetype{MinH=74,MaxH=79,MinW=270,MaxW=320,MinNum=90,MaxNum=99,AltMinNum=70,AltMaxNum=79,Focus=new[]{(R.Strength,.35f),(R.Tackling,.35f),(R.Speed,.15f),(R.Awareness,.15f)}}},
            {"LB", new Archetype{MinH=72,MaxH=76,MinW=230,MaxW=255,MinNum=50,MaxNum=59,AltMinNum=40,AltMaxNum=49,Focus=new[]{(R.Tackling,.35f),(R.Awareness,.25f),(R.Speed,.2f),(R.Coverage,.2f)}}},
            {"CB", new Archetype{MinH=69,MaxH=74,MinW=180,MaxW=205,MinNum=20,MaxNum=39,AltMinNum=1,AltMaxNum=19,Focus=new[]{(R.Coverage,.4f),(R.Speed,.35f),(R.Agility,.15f),(R.Catching,.1f)}}},
            {"S",  new Archetype{MinH=70,MaxH=74,MinW=195,MaxW=215,MinNum=20,MaxNum=49,AltMinNum=1,AltMaxNum=19,Focus=new[]{(R.Coverage,.3f),(R.Tackling,.25f),(R.Speed,.25f),(R.Awareness,.2f)}}},
            {"K",  new Archetype{MinH=69,MaxH=75,MinW=180,MaxW=215,MinNum=1,MaxNum=19,Focus=new[]{(R.KickAccuracy,.5f),(R.KickPower,.5f)}}},
            {"P",  new Archetype{MinH=72,MaxH=77,MinW=195,MaxW=225,MinNum=1,MaxNum=19,Focus=new[]{(R.KickPower,.55f),(R.KickAccuracy,.45f)}}},
            {"LS", new Archetype{MinH=72,MaxH=76,MinW=235,MaxW=255,MinNum=40,MaxNum=49,AltMinNum=60,AltMaxNum=69,Focus=new[]{(R.Blocking,.4f),(R.Awareness,.4f),(R.Strength,.2f)}}},
        };

        // ---------------- Public API ----------------

        public static League CreateDefault(int seed)
        {
            var rng = new Random(seed);
            var league = new League { Seed = seed };
            for (int i = 0; i < DefaultTeams.Length; i++)
            {
                var d = DefaultTeams[i];
                var team = new Team
                {
                    City = d[0], Nickname = d[1], Id = d[2],
                    PrimaryColor = d[3], SecondaryColor = d[4], TrimColor = d[5],
                    Conference = i / 16, Division = (i / 4) % 4,
                };
                RandomizeTeamPeople(league, team, rng);
                league.Teams.Add(team);
            }
            return league;
        }

        /// <summary>New players, coaches and mascot for one team (names, colors and city stay).</summary>
        public static void RandomizeTeamPeople(League league, Team team, Random rng)
        {
            team.Roster.Clear();
            var used = new HashSet<int>();
            foreach (var pc in Positions.RosterCounts)
                for (int depth = 0; depth < pc.Value; depth++)
                    team.Roster.Add(MakePlayer(league, pc.Key, depth, used, rng));
            SortRoster(team);

            team.HeadCoach = MakeCoach("Head Coach", rng);
            team.OffensiveCoordinator = MakeCoach("Offensive Coordinator", rng);
            team.DefensiveCoordinator = MakeCoach("Defensive Coordinator", rng);
            team.Mascot = new Mascot
            {
                Name = MascotPrefixes[rng.Next(MascotPrefixes.Length)] + " " + Singular(team.Nickname),
                AppearanceSeed = rng.Next(),
            };
        }

        /// <summary>Re-rolls one player. Keeps his position and jersey number.</summary>
        public static Player RandomizePlayer(League league, Team team, Player player, Random rng)
        {
            int depth = Math.Max(0, team.Roster.FindAll(p => p.Position == player.Position).IndexOf(player));
            var fresh = MakePlayer(league, player.Position, depth, new HashSet<int>(), rng);
            fresh.Number = player.Number;
            int idx = team.Roster.IndexOf(player);
            team.Roster[idx] = fresh;
            SortRoster(team);
            return fresh;
        }

        public static void RandomizeCoach(Coach coach, Random rng)
        {
            var c = MakeCoach(coach.Role, rng);
            coach.FirstName = c.FirstName; coach.LastName = c.LastName; coach.Age = c.Age;
            coach.Style = c.Style; coach.SkinTone = c.SkinTone; coach.AppearanceSeed = c.AppearanceSeed;
        }

        public static void RandomizeWholeLeague(League league, Random rng)
        {
            foreach (var t in league.Teams) RandomizeTeamPeople(league, t, rng);
        }

        public static void SortRoster(Team team)
        {
            team.Roster.Sort((a, b) =>
            {
                int c = Positions.Order(a.Position).CompareTo(Positions.Order(b.Position));
                return c != 0 ? c : b.Overall.CompareTo(a.Overall);
            });
        }

        // ---------------- Helpers ----------------

        static Player MakePlayer(League league, string pos, int depth, HashSet<int> usedNumbers, Random rng)
        {
            var a = Archetypes[pos];
            var p = new Player
            {
                Id = league.NextPlayerId++,
                FirstName = FirstNames[rng.Next(FirstNames.Length)],
                LastName = LastNames[rng.Next(LastNames.Length)],
                Position = pos,
                HeightInches = rng.Next(a.MinH, a.MaxH + 1),
                WeightLbs = rng.Next(a.MinW, a.MaxW + 1),
                SkinTone = rng.Next(6),
                AppearanceSeed = rng.Next(),
            };
            bool kicker = pos == "K" || pos == "P" || pos == "LS";
            p.Age = kicker ? rng.Next(22, 39) : 22 + (int)Math.Abs(Gauss(rng) * 4.5) + rng.Next(0, 3);
            if (p.Age > 36) p.Age = 36 - rng.Next(4);

            // Talent: starters better than backups, with plenty of variety.
            int starters = 1;
            foreach (var slot in Positions.StarterSlots) if (slot.Key == pos) starters = slot.Value;
            double mean = depth < starters ? 77 - depth * 1.5 : 67 - (depth - starters) * 3;
            int talent = Clamp((int)Math.Round(mean + Gauss(rng) * 6), 45, 97);

            var r = new int[(int)R.Count];
            for (int i = 0; i < r.Length; i++) r[i] = Clamp(30 + rng.Next(28) + (talent - 70) / 3, 20, 75);
            // Big men are slow, skill players are quick.
            if (pos == "OL" || pos == "DL") r[(int)R.Speed] = Clamp(r[(int)R.Speed] - 10, 20, 70);
            if (pos == "WR" || pos == "CB" || pos == "RB") r[(int)R.Agility] = Clamp(r[(int)R.Agility] + 10, 20, 80);
            if (!kicker) { r[(int)R.KickPower] = Clamp(r[(int)R.KickPower] - 15, 10, 60); r[(int)R.KickAccuracy] = Clamp(r[(int)R.KickAccuracy] - 15, 10, 60); }
            if (pos != "QB") { r[(int)R.ThrowPower] = Clamp(r[(int)R.ThrowPower] - 10, 10, 65); r[(int)R.ThrowAccuracy] = Clamp(r[(int)R.ThrowAccuracy] - 15, 10, 60); }

            float overall = 0f;
            foreach (var f in a.Focus)
            {
                int v = Clamp(talent + rng.Next(-7, 8), 35, 99);
                r[(int)f.r] = v;
                overall += v * f.w;
            }
            p.Overall = Clamp((int)Math.Round(overall), 40, 99);

            p.Speed = r[(int)R.Speed]; p.Strength = r[(int)R.Strength]; p.Agility = r[(int)R.Agility];
            p.Awareness = r[(int)R.Awareness]; p.ThrowPower = r[(int)R.ThrowPower]; p.ThrowAccuracy = r[(int)R.ThrowAccuracy];
            p.Catching = r[(int)R.Catching]; p.Carrying = r[(int)R.Carrying]; p.Blocking = r[(int)R.Blocking];
            p.Tackling = r[(int)R.Tackling]; p.Coverage = r[(int)R.Coverage]; p.KickPower = r[(int)R.KickPower];
            p.KickAccuracy = r[(int)R.KickAccuracy];

            p.Number = PickNumber(a, usedNumbers, rng);
            return p;
        }

        static int PickNumber(Archetype a, HashSet<int> used, Random rng)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                bool alt = a.AltMaxNum > 0 && rng.NextDouble() < 0.3;
                int n = alt ? rng.Next(a.AltMinNum, a.AltMaxNum + 1) : rng.Next(a.MinNum, a.MaxNum + 1);
                if (used.Add(n)) return n;
            }
            for (int n = 1; n <= 99; n++) if (used.Add(n)) return n;
            return 0;
        }

        static Coach MakeCoach(string role, Random rng) => new Coach
        {
            Role = role,
            FirstName = FirstNames[rng.Next(FirstNames.Length)],
            LastName = LastNames[rng.Next(LastNames.Length)],
            Age = rng.Next(36, 69),
            Style = CoachStyles[rng.Next(CoachStyles.Length)],
            SkinTone = rng.Next(6),
            AppearanceSeed = rng.Next(),
        };

        static string Singular(string nick)
        {
            if (nick.EndsWith("men")) return nick.Substring(0, nick.Length - 3) + "man";
            if (nick.EndsWith("ies")) return nick.Substring(0, nick.Length - 3) + "y";
            if (nick.EndsWith("s") && !nick.EndsWith("ss")) return nick.Substring(0, nick.Length - 1);
            return nick;
        }

        static double Gauss(Random rng)
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        }

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
