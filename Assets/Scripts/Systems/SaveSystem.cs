using System;
using System.IO;
using UnityEngine;

namespace ActionPlatformer
{
    public static class SaveSystem
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "action-platformer-save.json");
        public static event Action Changed;

        public static bool TryLoad(out GameData data)
        {
            data = null;
            try
            {
                if (!File.Exists(FilePath)) return false;
                var loaded = JsonUtility.FromJson<GameData>(File.ReadAllText(FilePath));
                if (loaded == null || (loaded.version != 1 && loaded.version != 2) || string.IsNullOrWhiteSpace(loaded.lastActiveScene) ||
                    !Finite(loaded.playerPosition.x) || !Finite(loaded.playerPosition.y) || !Finite(loaded.playerPosition.z) ||
                    !Finite(loaded.playerRotation.x) || !Finite(loaded.playerRotation.y) ||
                    !Finite(loaded.playerRotation.z) || !Finite(loaded.playerRotation.w)) return false;
                if (loaded.completedLevels == null) loaded.completedLevels = new System.Collections.Generic.List<string>();
                var q = loaded.playerRotation;
                if (q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w < 0.001f) return false;
                loaded.playerRotation = q.normalized;
                NormalizeLoadout(loaded);
                data = loaded;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Cannot read save: " + e.Message); return false; }
        }

        public static bool SavePose(string scene, Vector3 position, Quaternion rotation, string completedLevel = null)
        {
            if (!TryLoad(out var data))
            {
                if (File.Exists(FilePath)) { Debug.LogWarning("Existing save is unreadable or unsupported; not overwriting it."); return false; }
                data = new GameData();
            }
            data.lastActiveScene = scene;
            data.playerPosition = position;
            data.playerRotation = rotation;
            if (!string.IsNullOrEmpty(completedLevel) && !data.completedLevels.Contains(completedLevel))
                data.completedLevels.Add(completedLevel);
            return Write(data);
        }

        public static bool Write(GameData data)
        {
            var temporary = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
                else File.Move(temporary, FilePath);
            }
            catch (Exception e) { Debug.LogError("Cannot write save: " + e.Message); return false; }
            Changed?.Invoke();
            return true;
        }

        public static bool Reset()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(FilePath + ".tmp")) File.Delete(FilePath + ".tmp");
            }
            catch (Exception e) { Debug.LogError("Cannot reset save: " + e.Message); return false; }
            Changed?.Invoke();
            return true;
        }

        public static void NormalizeLoadout(GameData data)
        {
            string[] weapons = { "sword-shield", "greatsword", "warhammer", "polearm" };
            string[][] perks = { new[] { "duelist", "bulwark", "shieldbreaker" }, new[] { "sweeper", "executioner", "momentum" }, new[] { "crusher", "disruptor", "quick-recovery" }, new[] { "reach", "skirmisher", "impact" } };
            if (data.version == 1) { data.weaponId = weapons[0]; data.weaponPerkIds = null; }
            data.version = 2;
            if (Array.IndexOf(weapons, data.weaponId) < 0) data.weaponId = weapons[0];
            var normalized = new string[4];
            for (int i = 0; i < 4; i++)
            {
                string value = data.weaponPerkIds != null && i < data.weaponPerkIds.Length ? data.weaponPerkIds[i] : null;
                normalized[i] = Array.IndexOf(perks[i], value) >= 0 ? value : perks[i][0];
            }
            data.weaponPerkIds = normalized;
        }
        public static bool SaveLoadout(string weaponId, string[] perkIds)
        {
            if (!TryLoad(out var data)) { Debug.LogWarning("Cannot save loadout before a valid level pose has been saved."); return false; }
            data.weaponId = weaponId; data.weaponPerkIds = (string[])perkIds.Clone();
            NormalizeLoadout(data);
            return Write(data);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
}
