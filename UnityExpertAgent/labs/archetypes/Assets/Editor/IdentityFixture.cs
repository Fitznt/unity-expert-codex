using System;
using UnityEngine;

namespace UnityExpertLab
{
    public sealed class IdentityFixture : ScriptableObject
    {
        [Serializable]
        public sealed class Node
        {
            public int Value;
        }

        public Node InlineA;
        public Node InlineB;
        [SerializeReference] public Node SharedA;
        [SerializeReference] public Node SharedB;

        public static void CheckClone()
        {
            var source = CreateInstance<IdentityFixture>();
            var record = new Node { Value = 41 };
            source.InlineA = source.InlineB = record;
            source.SharedA = source.SharedB = record;
            var clone = Instantiate(source);
            try
            {
                clone.InlineA.Value++;
                clone.SharedA.Value++;
                if (clone.InlineB.Value != 41 || clone.SharedB.Value != 42 ||
                    !ReferenceEquals(clone.SharedA, clone.SharedB) || record.Value != 41)
                    throw new InvalidOperationException("Unexpected identity after cloning a serialized host.");
                Debug.Log("UNITY_EXPERT_IDENTITY_PASS inlineSibling=41 managedSibling=42 original=41");
            }
            finally
            {
                DestroyImmediate(clone);
                DestroyImmediate(source);
            }
        }
    }
}
