using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ThirdPersonAimCameraTests
{
    private const string MainCameraPrefabPath = "Assets/Resources/Prefabs/Main Camera.prefab";
    private const string PlayerPrefabPath = "Assets/Resources/Prefabs/Player.prefab";
    private const string SceneDemoPath = "Assets/Scenes/Scene_Demo.unity";
    private const int AimTestLayer = 31;
    private const int CollisionTestLayer = 30;

    [TearDown]
    public void TearDown()
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null
                && objects[i].name.StartsWith("ThirdPersonAimCameraTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(objects[i]);
            }
        }
    }

    [Test]
    public void WeaponBase_ExposesProtectedCameraAimDirectionContract()
    {
        MethodInfo method = RequireAimDirectionMethod();

        Assert.That(method.IsFamily, Is.True, "GetCameraAimDirection must be protected.");
        Assert.That(method.ReturnType, Is.EqualTo(typeof(Vector3)));
    }

    [Test]
    public void CameraAimDirection_WithoutHit_ReturnsExactCenterRayDirection()
    {
        Vector3 testOrigin = new Vector3(10000f, 2000f, -3000f);
        Camera camera = CreateCamera(testOrigin, Quaternion.Euler(13f, 37f, 0f));
        Component weapon = CreateWeapon(testOrigin + new Vector3(1f, 0f, 0f));
        LayerMask emptyLayers = 1 << CollisionTestLayer;
        Ray centerRay = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 direction = InvokeAimDirection(
            weapon,
            weapon.transform,
            camera,
            emptyLayers,
            20f);

        Assert.That(direction, Is.EqualTo(centerRay.direction));
    }

    [Test]
    public void CameraAimDirection_WithHits_IgnoresOwnerAndUsesNearestWorldHitFromMuzzle()
    {
        Vector3 testOrigin = new Vector3(12000f, 2500f, -4000f);
        Camera camera = CreateCamera(testOrigin, Quaternion.identity);
        Component weapon = CreateWeaponWithOwnerCollider(
            testOrigin + new Vector3(0f, 0f, 2f),
            testOrigin + new Vector3(1f, 0f, 0f));
        BoxCollider nearCollider = CreateBoxCollider(
            "ThirdPersonAimCameraTest_NearHit",
            testOrigin + new Vector3(0f, 0f, 5f),
            new Vector3(2f, 2f, 1f),
            AimTestLayer);
        CreateBoxCollider(
            "ThirdPersonAimCameraTest_FarHit",
            testOrigin + new Vector3(0f, 0f, 8f),
            new Vector3(2f, 2f, 1f),
            AimTestLayer);
        Physics.SyncTransforms();

        Ray centerRay = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Assert.That(nearCollider.Raycast(centerRay, out RaycastHit nearHit, 20f), Is.True);
        Vector3 expectedDirection = (nearHit.point - weapon.transform.position).normalized;
        LayerMask hitLayers = 1 << AimTestLayer;

        Vector3 direction = InvokeAimDirection(
            weapon,
            weapon.transform,
            camera,
            hitLayers,
            20f);

        Assert.That(Vector3.Distance(direction, expectedDirection), Is.LessThan(0.0001f));
    }

    [Test]
    public void CameraAndSweep_SelectFlyingHitboxThroughSensorsAndRespectSolidCover()
    {
        Vector3 origin = new Vector3(11500f, 2100f, -3150f);
        Camera camera = CreateCamera(origin, Quaternion.identity);
        Component gun = CreateWeaponWithOwnerCollider(origin + Vector3.forward, origin + Vector3.right);
        LayerMask layers = 1 << AimTestLayer;
        for (int i = 0; i < 36; i++)
        {
            var sensor = CreateBoxCollider("ThirdPersonAimCameraTest_Sensor" + i,
                origin + Vector3.forward * (2f + 0.1f * i), Vector3.one * 0.08f, AimTestLayer);
            sensor.isTrigger = true;
        }

        var target = CreateBoxCollider("ThirdPersonAimCameraTest_Flying",
            origin + Vector3.forward * 8f, Vector3.one, AimTestLayer);
        target.isTrigger = true;
        target.gameObject.AddComponent(RequireType("FlyingRangedEnemy"));
        var wall = CreateBoxCollider("ThirdPersonAimCameraTest_Cover",
            origin + Vector3.forward * 12f, Vector3.one, AimTestLayer);
        var projectileObject = new GameObject("ThirdPersonAimCameraTest_Projectile", typeof(SphereCollider));
        projectileObject.transform.position = origin;
        Component bullet = projectileObject.AddComponent(RequireType("Bullet"));
        bullet.GetType().GetMethod("Initialize", new[] { typeof(float), typeof(float), typeof(float),
            typeof(LayerMask), typeof(Transform) }).Invoke(bullet, new object[] { 10f, 200f, 2f, layers, gun.transform.root });

        void Expect(Collider expected)
        {
            Physics.SyncTransforms();
            Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            Assert.That(expected.Raycast(ray, out var contact, 20f), Is.True);
            var direction = InvokeAimDirection(gun, gun.transform, camera, layers, 20f);
            Assert.That(Vector3.Distance(direction, (contact.point - gun.transform.position).normalized), Is.LessThan(0.0001f));
            var args = new object[] { 20f, null };
            var method = RequireType("Projectile").GetMethod("TryGetContinuousHit", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(method.Invoke(bullet, args), Is.True);
            Assert.That(((RaycastHit)args[1]).collider, Is.SameAs(expected));
        }

        Expect(target);
        target.gameObject.layer = CollisionTestLayer;
        Expect(wall);
        target.gameObject.layer = AimTestLayer;
        wall.transform.position = origin + Vector3.forward * 6f;
        Expect(wall);
    }

    [Test]
    public void PlayerCameraFollow_ProjectsBodyAtConfiguredViewportAnchorAcrossViews()
    {
        Type followType = RequireType("PlayerCameraFollow");
        GameObject cameraObject = new GameObject(
            "ThirdPersonAimCameraTest_ProjectionCamera",
            typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.aspect = 16f / 9f;
        camera.fieldOfView = 60f;
        Component follow = cameraObject.AddComponent(followType);
        GameObject targetObject = new GameObject(
            "ThirdPersonAimCameraTest_ProjectionTarget",
            typeof(CharacterController));
        targetObject.transform.position = new Vector3(14000f, 1000f, 500f);
        CharacterController targetController = targetObject.GetComponent<CharacterController>();
        targetController.center = new Vector3(0f, 1f, 0f);
        targetController.height = 2f;
        Physics.SyncTransforms();

        PropertyInfo targetProperty = followType.GetProperty(
            "Target",
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(targetProperty, Is.Not.Null, "PlayerCameraFollow.Target is missing.");
        targetProperty.SetValue(follow, targetObject.transform);

        Vector3 targetBodyPosition = (Vector3)InvokePrivate(
            follow,
            "GetTargetBodyPosition",
            Type.EmptyTypes);
        Assert.That(
            Vector3.Distance(targetBodyPosition, targetController.bounds.center),
            Is.LessThan(0.0001f));
        Vector2 targetViewportPosition = ReadPrivateField<Vector2>(follow, "targetViewportPosition");

        Assert.That(targetViewportPosition.x, Is.EqualTo(0.42f).Within(0.0001f));
        Assert.That(targetViewportPosition.y, Is.EqualTo(0.42f).Within(0.0001f));
        AssertProjectedViewport(
            follow,
            camera,
            targetBodyPosition,
            Quaternion.Euler(12f, 25f, 0f),
            3f,
            targetViewportPosition);
        AssertProjectedViewport(
            follow,
            camera,
            targetBodyPosition,
            Quaternion.Euler(-18f, 127f, 0f),
            7f,
            targetViewportPosition);
    }

    [Test]
    public void CameraCollision_CloseSurface_CanPullInsideLegacyMinimumWithoutCrossingSurface()
    {
        Type followType = RequireType("PlayerCameraFollow");
        GameObject cameraObject = new GameObject("ThirdPersonAimCameraTest_CollisionCamera");
        Component follow = cameraObject.AddComponent(followType);
        Vector3 focusPosition = new Vector3(16000f, 1800f, -800f);
        Vector3 cameraDirection = Vector3.back * 4f;
        const float collisionRadius = 0.25f;
        const float collisionOffset = 0.1f;
        const float legacyMinDistance = 1.2f;
        LayerMask collisionLayers = 1 << CollisionTestLayer;

        SetPrivateField(follow, "smoothedFocusPosition", focusPosition);
        SetPrivateField(follow, "distance", 4f);
        SetPrivateField(follow, "collisionRadius", collisionRadius);
        SetPrivateField(follow, "collisionOffset", collisionOffset);
        SetPrivateField(follow, "minDistance", legacyMinDistance);
        SetPrivateField(follow, "collisionLayers", collisionLayers);
        CreateBoxCollider(
            "ThirdPersonAimCameraTest_CloseWall",
            focusPosition + Vector3.back * 0.8f,
            new Vector3(4f, 4f, 0.2f),
            CollisionTestLayer);
        Physics.SyncTransforms();

        Assert.That(
            Physics.SphereCast(
                focusPosition,
                collisionRadius,
                Vector3.back,
                out RaycastHit hit,
                4f,
                collisionLayers,
                QueryTriggerInteraction.Ignore),
            Is.True);

        float resolvedDistance = (float)InvokePrivate(
            follow,
            "GetCollisionAdjustedDistance",
            new[] { typeof(Vector3) },
            cameraDirection);
        float expectedDistance = Mathf.Max(hit.distance - collisionOffset, 0.01f);

        Assert.That(resolvedDistance, Is.GreaterThanOrEqualTo(0f));
        Assert.That(resolvedDistance, Is.LessThan(legacyMinDistance));
        Assert.That(resolvedDistance, Is.EqualTo(expectedDistance).Within(0.001f));
    }

    [Test]
    public void ProjectLayers_ReserveSevenAndEightForCameraCollisionWorld()
    {
        Assert.That(LayerMask.LayerToName(7), Is.EqualTo("Map"));
        Assert.That(LayerMask.LayerToName(8), Is.EqualTo("Obstacle"));
    }

    [Test]
    public void MainCameraPrefab_HasApprovedThirdPersonFollowConfiguration()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);

        Assert.That(prefab, Is.Not.Null, $"Missing camera prefab: {MainCameraPrefabPath}");
        Component follow = prefab.GetComponent(RequireType("PlayerCameraFollow"));
        Assert.That(follow, Is.Not.Null, "Main Camera prefab is missing PlayerCameraFollow.");
        AssertFollowConfiguration(follow);
    }

    [Test]
    public void SceneDemo_MainCameraHasApprovedThirdPersonFollowConfiguration()
    {
        Scene scene = EditorSceneManager.OpenPreviewScene(SceneDemoPath);

        try
        {
            Component follow = FindMainCameraFollow(scene);
            Assert.That(follow, Is.Not.Null, "Scene_Demo is missing a Main Camera with PlayerCameraFollow.");
            AssertFollowConfiguration(follow);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void PlayerPrefab_HasAutomaticFullyTransparentProximityFader()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);

        Assert.That(prefab, Is.Not.Null, $"Missing player prefab: {PlayerPrefabPath}");
        Component fader = prefab.GetComponent(RequireType("PlayerCameraProximityFader"));
        Assert.That(fader, Is.Not.Null, "Player prefab is missing PlayerCameraProximityFader.");

        using SerializedObject serializedFader = new SerializedObject(fader);
        Assert.That(ReadSerializedProperty(serializedFader, "cameraTransform").objectReferenceValue, Is.Null);
        Assert.That(ReadSerializedProperty(serializedFader, "useMainCameraWhenMissing").boolValue, Is.True);
        Assert.That(ReadSerializedProperty(serializedFader, "fadeStartDistance").floatValue, Is.EqualTo(2f));
        Assert.That(ReadSerializedProperty(serializedFader, "fadeEndDistance").floatValue, Is.EqualTo(1.2f));
        Assert.That(ReadSerializedProperty(serializedFader, "minAlpha").floatValue, Is.Zero);
        Assert.That(ReadSerializedProperty(serializedFader, "includeChildren").boolValue, Is.True);
    }

    private static void AssertProjectedViewport(
        Component follow,
        Camera camera,
        Vector3 bodyPosition,
        Quaternion cameraRotation,
        float cameraDistance,
        Vector2 expectedViewport)
    {
        camera.transform.rotation = cameraRotation;
        Vector3 cameraPosition = (Vector3)InvokePrivate(
            follow,
            "GetDesiredPosition",
            new[] { typeof(Quaternion), typeof(Vector3), typeof(float) },
            cameraRotation,
            bodyPosition,
            cameraDistance);
        camera.transform.position = cameraPosition;

        Vector3 projected = camera.WorldToViewportPoint(bodyPosition);
        Assert.That(projected.z, Is.GreaterThan(0f));
        Assert.That(projected.x, Is.EqualTo(expectedViewport.x).Within(0.002f));
        Assert.That(projected.y, Is.EqualTo(expectedViewport.y).Within(0.002f));
    }

    private static void AssertFollowConfiguration(Component follow)
    {
        using SerializedObject serializedFollow = new SerializedObject(follow);
        Vector2 viewportPosition = ReadSerializedProperty(
            serializedFollow,
            "targetViewportPosition").vector2Value;
        Vector3 focusOffset = ReadSerializedProperty(serializedFollow, "focusOffset").vector3Value;

        Assert.That(viewportPosition.x, Is.EqualTo(0.42f).Within(0.0001f));
        Assert.That(viewportPosition.y, Is.EqualTo(0.42f).Within(0.0001f));
        Assert.That(focusOffset, Is.EqualTo(new Vector3(0f, 0.8f, 0f)));
        Assert.That(ReadSerializedProperty(serializedFollow, "collisionLayers").intValue, Is.EqualTo(384));
        Assert.That(ReadSerializedProperty(
            serializedFollow,
            "useMapAndObstacleCollisionLayers").boolValue, Is.True);
    }

    private static SerializedProperty ReadSerializedProperty(
        SerializedObject serializedObject,
        string propertyName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"{serializedObject.targetObject.GetType().Name}.{propertyName} is missing.");
        return property;
    }

    private static Component FindMainCameraFollow(Scene scene)
    {
        Type followType = RequireType("PlayerCameraFollow");
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Camera camera = roots[i].GetComponent<Camera>();
            if (camera != null && roots[i].CompareTag("MainCamera"))
            {
                return roots[i].GetComponent(followType);
            }
        }

        return null;
    }

    private static Camera CreateCamera(Vector3 position, Quaternion rotation)
    {
        GameObject cameraObject = new GameObject(
            "ThirdPersonAimCameraTest_AimCamera",
            typeof(Camera));
        cameraObject.transform.SetPositionAndRotation(position, rotation);
        return cameraObject.GetComponent<Camera>();
    }

    private static Component CreateWeapon(Vector3 position)
    {
        GameObject weaponObject = new GameObject("ThirdPersonAimCameraTest_Weapon");
        weaponObject.transform.position = position;
        return weaponObject.AddComponent(RequireType("GunWeapon"));
    }

    private static Component CreateWeaponWithOwnerCollider(
        Vector3 ownerPosition,
        Vector3 weaponPosition)
    {
        GameObject owner = new GameObject("ThirdPersonAimCameraTest_Owner");
        owner.transform.position = ownerPosition;
        owner.layer = AimTestLayer;
        owner.AddComponent<BoxCollider>().size = Vector3.one;

        GameObject weaponObject = new GameObject("ThirdPersonAimCameraTest_OwnedWeapon");
        weaponObject.transform.SetParent(owner.transform, true);
        weaponObject.transform.position = weaponPosition;
        return weaponObject.AddComponent(RequireType("GunWeapon"));
    }

    private static BoxCollider CreateBoxCollider(
        string name,
        Vector3 position,
        Vector3 size,
        int layer)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.position = position;
        gameObject.layer = layer;
        BoxCollider collider = gameObject.AddComponent<BoxCollider>();
        collider.size = size;
        return collider;
    }

    private static Vector3 InvokeAimDirection(
        Component weapon,
        Transform origin,
        Camera camera,
        LayerMask hitLayers,
        float range)
    {
        return (Vector3)RequireAimDirectionMethod().Invoke(
            weapon,
            new object[] { origin, camera, hitLayers, range });
    }

    private static MethodInfo RequireAimDirectionMethod()
    {
        Type weaponBaseType = RequireType("WeaponBase");
        MethodInfo method = weaponBaseType.GetMethod(
            "GetCameraAimDirection",
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[] { typeof(Transform), typeof(Camera), typeof(LayerMask), typeof(float) },
            null);
        Assert.That(
            method,
            Is.Not.Null,
            "WeaponBase is missing protected GetCameraAimDirection(Transform, Camera, LayerMask, float).");
        return method;
    }

    private static object InvokePrivate(
        Component target,
        string methodName,
        Type[] parameterTypes,
        params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            parameterTypes,
            null);
        Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName} is missing.");
        return method.Invoke(target, arguments);
    }

    private static T ReadPrivateField<T>(Component target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{target.GetType().Name}.{fieldName} is missing.");
        return (T)field.GetValue(target);
    }

    private static void SetPrivateField(Component target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{target.GetType().Name}.{fieldName} is missing.");
        field.SetValue(target, value);
    }

    private static Type RequireType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != "Assembly-CSharp")
            {
                continue;
            }

            Type type = assembly.GetType(typeName);
            Assert.That(type, Is.Not.Null, $"Assembly-CSharp is missing {typeName}.");
            return type;
        }

        Assert.Fail("Assembly-CSharp is not loaded.");
        return null;
    }
}
