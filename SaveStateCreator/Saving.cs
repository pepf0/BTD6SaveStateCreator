using Microsoft.Win32;
using System.IO;

namespace SaveStateCreator
{
    internal static class Saving
    {
        public static readonly string appdataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BTD6SaveStateCreator");
        public static void CreateSaveState(string btdSavesPath, string saveName)
        {
            string saveToPath = Path.Combine(appdataPath, saveName);
            if (!Directory.Exists(appdataPath))
                Directory.CreateDirectory(appdataPath);

            if (File.Exists(btdSavesPath))
            {
                File.Copy(btdSavesPath, saveToPath, true);
            }
            else
                throw new ArgumentException($"The file {btdSavesPath} does not exist or is not a valid save file.", nameof(btdSavesPath));
        }

        public static void LoadSaveState(string btdSavesPath, string saveName)
        {
            string saveToPath = Path.Combine(appdataPath, saveName);
            if (!File.Exists(saveToPath))
                throw new ArgumentException($"The path {saveToPath} is not a valid save file.", nameof(saveToPath));

            BackupCurrentSave(btdSavesPath);
            File.Copy(saveToPath, btdSavesPath, true);
        }

        static void BackupCurrentSave(string btdSavesPath)
        {
            if (!File.Exists(btdSavesPath)) return;

            var backupDir = Path.Combine(appdataPath, "Backups");
            Directory.CreateDirectory(backupDir);
            File.Copy(btdSavesPath, Path.Combine(backupDir, $"Profile_{DateTime.Now:yyyyMMdd_HHmmss}.Save"), true);

            foreach (var old in Directory.GetFiles(backupDir).OrderByDescending(File.GetCreationTime).Skip(10))
                File.Delete(old);
        }
        public record SteamProfile(string SavePath, string AccountId, string Name);
        public static List<SteamProfile> GetAllProfiles()
        {

            var result = new List<SteamProfile>();
            var steamPath = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")?.GetValue("SteamPath") as string;
            if (steamPath == null) return result;

            var userdata = Path.Combine(steamPath, "userdata");
            if (!Directory.Exists(userdata)) return result;

            var names = GetAccountNames(steamPath);
            foreach (var dir in Directory.GetDirectories(userdata))
            {
                if (Path.GetFileName(dir) == "0") continue;
                var save = Path.Combine(dir, "960090", "local", "link", "PRODUCTION", "current", "Profile.Save");
                if (!File.Exists(save)) continue;

                var id = Path.GetFileName(dir);
                names.TryGetValue(id, out var name);
                result.Add(new SteamProfile(save, id, name ?? "Unknown"));
            }
            return result;
        }

        static Dictionary<string, string> GetAccountNames(string steamPath)
        {
            var map = new Dictionary<string, string>();
            var file = Path.Combine(steamPath, "config", "loginusers.vdf");
            if (!File.Exists(file)) return map;

            var text = File.ReadAllText(file);
            var rx = new System.Text.RegularExpressions.Regex("\"(\\d{17})\"\\s*\\{[^}]*?\"PersonaName\"\\s*\"([^\"]*)\"");
            foreach (System.Text.RegularExpressions.Match m in rx.Matches(text))
            {
                var id32 = ulong.Parse(m.Groups[1].Value) - 76561197960265728UL;
                map[id32.ToString()] = m.Groups[2].Value;
            }
            return map;
        }

    }
}
