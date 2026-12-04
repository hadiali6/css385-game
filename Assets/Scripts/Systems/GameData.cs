using System;
using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    [Serializable]
    public sealed class GameData
    {
        public int version = 2;
        public List<string> completedLevels = new List<string>();
        public string lastActiveScene = "";
        public string weaponId = "sword-shield";
        public string[] weaponPerkIds = { "duelist", "sweeper", "crusher", "reach" };
        public Vector3 playerPosition;
        public Quaternion playerRotation = Quaternion.identity;
    }
}
