using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityExpertLab
{
    // Run in a disposable copy. The suite deliberately exercises save/reopen and import.
    public static class EngineLab
    {
        public static void Run()
        {
            if (!Application.isBatchMode || !System.IO.File.Exists("UnityExpertScratch.flag"))
                throw new InvalidOperationException("Run the suite through labs/run.py in a new scratch project.");
            ArchetypeLab.Run();
            JobsLab.Run();
            ToggleBenchmark.Run();
            TestSpaceAndMotion();
            TestQueries();
            TestForces();
            TestOverrides();
            IdentityFixture.CheckClone();
            InventoryLab.Run();
            SaveLab.Run();
            Debug.Log("UNITY_EXPERT_SUITE_PASS " + Application.unityVersion);
        }

        static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        static void TestSpaceAndMotion()
        {
            var root = new GameObject("Offset").transform;
            var clip = new AnimationClip();
            var mesh = new Mesh();
            try
            {
                root.SetPositionAndRotation(new Vector3(4, 2, 1), Quaternion.Euler(0, 90, 0));
                root.localScale = new Vector3(2, 3, 4);
                var axis = Vector3.forward;
                var point = root.TransformPoint(axis);
                var vector = root.TransformVector(axis);
                var direction = root.TransformDirection(axis);
                Check(point == new Vector3(8, 2, 1) && vector == Vector3.right * 4 &&
                      direction == Vector3.right && root.InverseTransformPoint(point) == axis,
                      "Point, vector or direction conversion failed.");
                var child = new GameObject("Probe").transform;
                child.SetParent(root, false);
                clip.SetCurve("", typeof(Transform), "localPosition.z", AnimationCurve.Linear(0, 0, 1, 2));
                clip.SampleAnimation(child.gameObject, 0.5f);
                Check(child.localPosition == axis && child.position == point, "Unexpected clip sample.");
                child.SetParent(null, true);
                bool keptPosition = child.position == point;
                child.SetParent(root, false);
                Check(keptPosition, "Detaching changed world position.");
                root.gameObject.SetActive(false);
                Check(child.gameObject.activeSelf && !child.gameObject.activeInHierarchy, "Activation propagation failed.");
                mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
                mesh.triangles = new[] { 0, 1, 2 };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Check(mesh.normals[0] == Vector3.forward && mesh.bounds.size == new Vector3(1, 1, 0),
                      "Triangle orientation or local bounds incorrect.");
                Debug.Log($"UNITY_EXPERT_SPACE_PASS point={point} vector={vector} direction={direction} clipZ=1 meshNormal=+Z");
            }
            finally
            {
                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root.gameObject);
            }
        }

        static void TestQueries()
        {
            // Dedicated batch scene. Layer 8 is reserved for the two fixture objects.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var first = new GameObject("Solid") { layer = 8 };
            var second = new GameObject("Trigger") { layer = 8 };
            first.AddComponent<BoxCollider>();
            second.transform.position = Vector3.forward * 3;
            second.AddComponent<BoxCollider>().isTrigger = true;
            Physics.SyncTransforms();
            var ray = new Ray(Vector3.back * 5, Vector3.forward);
            const int layer = 1 << 8;
            var buffer = new RaycastHit[1];
            int stored = Physics.RaycastNonAlloc(ray, buffer, 10, layer, QueryTriggerInteraction.Collide);
            var all = Physics.RaycastAll(ray, 10, layer, QueryTriggerInteraction.Collide);
            var solids = Physics.RaycastAll(ray, 10, layer, QueryTriggerInteraction.Ignore);
            Check(stored == 1 && all.Length == 2 && solids.Length == 1 && solids[0].collider.gameObject == first,
                  "Unexpected capacity or trigger filtering.");
            Check(!Physics.Raycast(ray, 10, 1 << 9), "Layer filter admitted the fixture.");
            first.transform.position = Vector3.right * 5;
            Physics.SyncTransforms();
            Check(!Physics.Raycast(ray, 10, layer, QueryTriggerInteraction.Ignore), "Stale collider after sync.");
            Check(Physics2D.OverlapPoint(Vector2.zero, layer) == null, "Unexpected 2D fixture.");
            var box2D = second.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();
            Check(Physics2D.OverlapPoint(Vector2.zero, layer) == box2D, "2D overlap missed the collider.");
            Debug.Log("UNITY_EXPERT_QUERIES_PASS stored=1 all=2 solids=1 movedSolidHits=0 overlap2D=True");
        }

        static void TestForces()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var oldMode = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var modes = new[] { ForceMode.Force, ForceMode.Acceleration, ForceMode.Impulse, ForceMode.VelocityChange };
                var expected = new[] { 0.1f, 0.2f, 5f, 10f };
                var bodies = new Rigidbody[modes.Length];
                for (int i = 0; i < modes.Length; i++)
                {
                    var body = new GameObject(modes[i].ToString()).AddComponent<Rigidbody>();
                    body.useGravity = false;
                    body.mass = 2;
                    body.linearDamping = 0;
                    body.AddForce(Vector3.right * 10, modes[i]);
                    bodies[i] = body;
                }
                Physics.Simulate(0.02f);
                for (int i = 0; i < bodies.Length; i++)
                {
                    float actual = bodies[i].linearVelocity.x;
                    Check(Mathf.Abs(actual - expected[i]) < 0.00001f, $"{modes[i]} produced {actual}");
                }
                Debug.Log("UNITY_EXPERT_FORCES_PASS mass=2 dt=0.02 deltaV=0.1/0.2/5/10");
            }
            finally
            {
                Physics.simulationMode = oldMode;
            }
        }

        static void TestOverrides()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath("Assets/Fixture.prefab");
            string scenePath = AssetDatabase.GenerateUniqueAssetPath("Assets/Overrides.unity");
            var root = new GameObject("Base");
            root.AddComponent<BoxCollider>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Check(prefab, "Prefab save failed.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var collider = instance.GetComponent<BoxCollider>();
            collider.size = Vector3.one * 3;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            Check(EditorSceneManager.SaveScene(scene, scenePath), "Scene save failed.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var restored = EditorSceneManager.OpenScene(scenePath).GetRootGameObjects()[0];
            Check(PrefabUtility.GetCorrespondingObjectFromSource(restored) == prefab &&
                  restored.GetComponent<BoxCollider>().size == Vector3.one * 3 &&
                  prefab.GetComponent<BoxCollider>().size == Vector3.one,
                  "Override/source failed round trip.");
            Debug.Log("UNITY_EXPERT_PREFAB_PASS saved instance size=3, source size=1, link retained");
        }
    }
}
