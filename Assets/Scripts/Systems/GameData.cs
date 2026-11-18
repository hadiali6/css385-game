using System;
using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    [Serializable]
    public sealed class GameData
    {
        public int version = 1;
        public List<string> completedLevels = new List<string>();
        public string lastActiveScene = "";
        public Vector3 playerPosition;
        public Quaternion playerRotation = Quaternion.identity;
    }
}
