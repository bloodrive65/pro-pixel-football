using System;
using System.IO;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Local saves. Files live in a "Saves" folder next to the game (portable). In the Unity editor
    /// that is the project folder. If that folder can't be written, it falls back to
    /// Documents/My Games/Pro Pixel Football/Saves.
    ///
    /// Every write is safe: the new file is written to a temp file first, then swapped in, and the
    /// last 3 versions are kept as backups (league.bak1.json is the newest backup).
    /// </summary>
    public static class SaveSystem
    {
        public const string LeagueFile = "league.json";
        const int Backups = 3;

        static string folder;

        /// <summary>Raised after every successful save (UI shows a "Saved" notice).</summary>
        public static event Action<string> Saved;

        public static string Folder
        {
            get
            {
                if (folder != null) return folder;
                // Application.dataPath is "<game>/<name>_Data" in a build and "<project>/Assets" in the editor.
                string portable = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Saves");
                folder = CanWrite(portable)
                    ? portable
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Pro Pixel Football", "Saves");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        public static string LeaguePath => Path.Combine(Folder, LeagueFile);
        public static bool HasLeague => File.Exists(LeaguePath) || File.Exists(BackupPath(1));

        public static void SaveLeague(League league, string reason)
        {
            league.LastSaved = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string json = JsonUtility.ToJson(league, true);
            WriteSafely(LeaguePath, json);
            Debug.Log("[PPF] Saved league (" + reason + ") to " + LeaguePath);
            Saved?.Invoke(reason);
        }

        /// <summary>Loads the league. If the main file is damaged, tries the backups, newest first.</summary>
        public static League LoadLeague()
        {
            for (int i = 0; i <= Backups; i++)
            {
                string path = i == 0 ? LeaguePath : BackupPath(i);
                if (!File.Exists(path)) continue;
                try
                {
                    var league = JsonUtility.FromJson<League>(File.ReadAllText(path));
                    if (league != null && league.Teams != null && league.Teams.Count > 0)
                    {
                        if (i > 0) Debug.LogWarning("[PPF] Main save was unreadable; loaded backup " + path);
                        return league;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PPF] Could not read " + path + ": " + e.Message);
                }
            }
            return null;
        }

        static string BackupPath(int n) => Path.Combine(Folder, "league.bak" + n + ".json");

        static void WriteSafely(string path, string contents)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, contents);
            if (File.Exists(path))
            {
                // Shift backups: bak2 -> bak3, bak1 -> bak2, then current -> bak1 during the swap.
                for (int i = Backups; i > 1; i--)
                {
                    string from = BackupPath(i - 1), to = BackupPath(i);
                    if (!File.Exists(from)) continue;
                    if (File.Exists(to)) File.Delete(to);
                    File.Move(from, to);
                }
                string bak1 = BackupPath(1);
                if (File.Exists(bak1)) File.Delete(bak1);
                File.Replace(tmp, path, bak1);
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        static bool CanWrite(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string test = Path.Combine(dir, ".write_test");
                File.WriteAllText(test, "ok");
                File.Delete(test);
                return true;
            }
            catch { return false; }
        }
    }

    /// <summary>Holds the loaded league while the game runs (survives scene changes).</summary>
    public static class GameSession
    {
        public static League League;

        public static bool EnsureLoaded()
        {
            if (League == null && SaveSystem.HasLeague) League = SaveSystem.LoadLeague();
            return League != null;
        }

        public static void NewLeague()
        {
            League = LeagueGenerator.CreateDefault(Environment.TickCount);
            SaveSystem.SaveLeague(League, "new league");
        }

        public static void AutoSave(string reason)
        {
            if (League != null) SaveSystem.SaveLeague(League, reason);
        }
    }
}
