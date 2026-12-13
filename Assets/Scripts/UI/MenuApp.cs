using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// The only component in the MainMenu scene. Loads (or silently creates) the league, wires the
    /// runtime hooks the menus need, creates the pixel UI host and shows the main menu.
    /// </summary>
    public class MenuApp : MonoBehaviour
    {
        /// <summary>Camera clear color for the menu scene (used by the scene builder).</summary>
        public static readonly Color Bg = new Color(0.03f, 0.03f, 0.04f, 1f);

        UiHost host;

        void Awake()
        {
            MenuServices.SaveHook = GameSession.AutoSave;
            MenuServices.SaveFolderHook = () => SaveSystem.Folder;
            MenuServices.OpenSaveFolderHook = OpenSaveFolder;
            MenuServices.VersionHook = () => Application.version;
            SettingsScreen.FullscreenGet = () => Screen.fullScreen;
            SettingsScreen.FullscreenSet = on =>
            {
                if (on) Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                else Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.fullScreen = on;
            };
        }

        void Start()
        {
            EnsureLeague();
            host = UiHost.Create("Menu UI", 0, false);
            host.Push(new MainMenuScreen());
        }

        /// <summary>
        /// Makes sure a league is loaded. On the very first run a default league is created and saved
        /// silently so Exhibition works right away. Returns false only if even that failed.
        /// </summary>
        public static bool EnsureLeague()
        {
            if (GameSession.League != null) return true;
            try
            {
                if (GameSession.EnsureLoaded()) return true;
                GameSession.NewLeague();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PPF] Could not load or save the league: " + e.Message);
                // Still let the player play: keep an unsaved league in memory.
                if (GameSession.League == null) GameSession.League = LeagueGenerator.CreateDefault(Environment.TickCount);
            }
            return GameSession.League != null;
        }

        /// <summary>Replaces the league with a fresh one (the old file is kept as a backup by SaveSystem).</summary>
        public static void NewLeague()
        {
            try { GameSession.NewLeague(); }
            catch (Exception e)
            {
                Debug.LogWarning("[PPF] New league could not be saved: " + e.Message);
                GameSession.League = LeagueGenerator.CreateDefault(Environment.TickCount);
            }
        }

        static void OpenSaveFolder()
        {
            try
            {
                string folder = SaveSystem.Folder.Replace('\\', '/');
                Application.OpenURL("file:///" + folder);
            }
            catch (Exception e) { Debug.LogWarning("[PPF] Could not open the save folder: " + e.Message); }
        }
    }
}
