using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class BakeNavMeshByLayer
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SurfaceObjectName = "Navmesh";
    private const string NavMeshDataDirectory = "Assets/Scenes/SampleScene";
    private const string NavMeshDataPath = NavMeshDataDirectory + "/Navmesh.asset";

    [MenuItem("Tools/NavMesh/Bake Map And Obstacle Layers")]
    public static void Bake()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject surfaceObject = GameObject.Find(SurfaceObjectName);
        if (surfaceObject == null)
        {
            surfaceObject = new GameObject(SurfaceObjectName);
        }

        NavMeshSurface surface = surfaceObject.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = surfaceObject.AddComponent<NavMeshSurface>();
        }

        int mapLayer = LayerMask.NameToLayer("Map");
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        if (mapLayer < 0)
        {
            throw new System.InvalidOperationException("Layer 'Map' was not found.");
        }

        LayerMask bakeLayers = 1 << mapLayer;
        if (obstacleLayer >= 0)
        {
            bakeLayers |= 1 << obstacleLayer;
        }

        surface.collectObjects = CollectObjects.All;
        surface.layerMask = bakeLayers;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.defaultArea = NavMesh.GetAreaFromName("Walkable");
        surface.ignoreNavMeshAgent = true;
        surface.ignoreNavMeshObstacle = true;
        surface.RemoveData();
        surface.navMeshData = null;
        surface.BuildNavMesh();

        if (surface.navMeshData == null)
        {
            throw new System.InvalidOperationException("NavMesh build completed without creating NavMeshData.");
        }

        if (!Directory.Exists(NavMeshDataDirectory))
        {
            Directory.CreateDirectory(NavMeshDataDirectory);
        }

        AssetDatabase.DeleteAsset(NavMeshDataPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshDataPath);
        surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshDataPath);
        surface.RemoveData();
        surface.AddData();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Baked NavMesh for layers Map{(obstacleLayer >= 0 ? " and Obstacle" : string.Empty)} into {NavMeshDataPath}.");
    }
}
