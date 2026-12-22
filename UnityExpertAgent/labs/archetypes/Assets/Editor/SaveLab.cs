using System;
using UnityEngine;

namespace UnityExpertLab
{
    public static class SaveLab
    {
        [Serializable]
        class InitializedSave
        {
            public int schema = 7;
            public int coins;
        }

        [Serializable]
        class RawSave
        {
            public int schema;
            public int coins;
        }

        public static void Run()
        {
            const string legacy = "{\"coins\":42}";
            var initialized = JsonUtility.FromJson<InitializedSave>(legacy);
            var raw = JsonUtility.FromJson<RawSave>(legacy);
            if (raw.schema != 0 || raw.coins != 42 || initialized.coins != 42)
                throw new InvalidOperationException("Legacy payload or schema sentinel lost.");
            raw.schema = 7;
            var restored = JsonUtility.FromJson<RawSave>(JsonUtility.ToJson(raw));
            if (restored.schema != 7 || restored.coins != 42)
                throw new InvalidOperationException("Migrated payload failed to round-trip.");
            bool linearVelocity = typeof(Rigidbody).GetProperty("linearVelocity") != null;
            Debug.Log($"UNITY_EXPERT_SAVE_PASS editor={Application.unityVersion} initialized={initialized.schema} raw=0 migrated={restored.schema} coins={restored.coins} hasLinearVelocity={linearVelocity}");
        }
    }
}
