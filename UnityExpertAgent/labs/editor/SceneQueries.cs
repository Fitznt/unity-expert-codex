// Unity Pipeline script eval input. Run in Edit Mode.
if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
    throw new System.InvalidOperationException("Run this probe in Edit Mode.");

var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
    UnityEditor.SceneManagement.NewSceneMode.Additive);
try
{
    UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
    if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != scene)
        throw new System.InvalidOperationException("Scratch scene is not active.");
    var root = new UnityEngine.GameObject("Parent");
    root.transform.position = new UnityEngine.Vector3(4, 2, 1);
    root.transform.rotation = UnityEngine.Quaternion.Euler(0, 90, 0);
    root.transform.localScale = new UnityEngine.Vector3(2, 3, 4);
    var child = new UnityEngine.GameObject("Target");
    child.transform.SetParent(root.transform, false);
    child.transform.localPosition = UnityEngine.Vector3.forward;
    var box = child.AddComponent<UnityEngine.BoxCollider>();
    var expected = new UnityEngine.Vector3(8, 2, 1);
    float error = UnityEngine.Vector3.Distance(child.transform.position, expected);
    if (error > 0.0001f)
        throw new System.InvalidOperationException("Parent-space offset mismatch: " + error);

    var origin = expected + UnityEngine.Vector3.up * 10;
    // Additive Editor scenes share 3D physics. Match the fixture by identity.
    System.Func<bool> hitsBox = () => System.Array.Exists(
        UnityEngine.Physics.RaycastAll(origin, UnityEngine.Vector3.down, 20, ~0, UnityEngine.QueryTriggerInteraction.Collide),
        candidate => candidate.collider == box);
    UnityEngine.Physics.SyncTransforms();
    bool hitTarget = hitsBox();
    root.SetActive(false);
    bool selfActive = child.activeSelf;
    bool hierarchyActive = child.activeInHierarchy;
    UnityEngine.Physics.SyncTransforms();
    bool hitInactive = hitsBox();
    if (!hitTarget || !selfActive || hierarchyActive || hitInactive)
        throw new System.InvalidOperationException($"hit={hitTarget}, self={selfActive}, hierarchy={hierarchyActive}, inactive hit={hitInactive}");
    return $"SCENE_QUERY_PASS worldOffsetError={error}, hitTarget={hitTarget}, activeSelf={selfActive}, activeInHierarchy={hierarchyActive}, hitAfterDisable={hitInactive}";
}
finally
{
    UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
