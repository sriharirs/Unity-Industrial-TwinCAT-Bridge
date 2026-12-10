using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndustrialTwin;

/// <summary>
/// Menu: Industrial > Build Base Scene
/// Generates the conveyor-line scene (belt, motor, sensor, signal tower) and
/// saves it to Assets/Scenes/IndustrialLine.unity. Safe to re-run.
/// </summary>
public static class IndustrialSceneBuilder
{
    const float L = 6f;     // belt length
    const float W = 1f;     // belt width
    const float H = 0.8f;   // belt top height

    [MenuItem("Industrial/Build Base Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Scenes");

        var floorMat   = Mat("Floor",     new Color(0.32f, 0.34f, 0.37f));
        var steelMat   = Mat("Steel",     new Color(0.55f, 0.58f, 0.62f));
        var beltMat    = Mat("Belt",      new Color(0.12f, 0.12f, 0.13f));
        var stripeMat  = Mat("BeltStripe", new Color(0.32f, 0.32f, 0.34f));
        var motorMat   = Mat("Motor",     new Color(0.10f, 0.35f, 0.70f));
        var markerMat  = Mat("Marker",    new Color(0.95f, 0.95f, 0.95f));
        var boxMat     = Mat("Box",       new Color(0.80f, 0.55f, 0.25f));
        var sensorMat  = Mat("SensorIndicator", new Color(0.2f, 0.9f, 0.3f));
        var redMat     = Mat("LightRed",    Color.red);
        var yellowMat  = Mat("LightYellow", new Color(1f, 0.8f, 0f));
        var greenMat   = Mat("LightGreen",  Color.green);

        var root = new GameObject("ConveyorLine").transform;
        Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0, -0.05f, 0), new Vector3(12, 0.1f, 8), floorMat);

        // ---- Conveyor belt ----
        var beltGO = new GameObject("ConveyorBelt");
        beltGO.transform.SetParent(root, false);
        var belt = beltGO.AddComponent<ConveyorBelt>();
        var t = beltGO.transform;

        Prim(PrimitiveType.Cube, "BeltSurface", t, new Vector3(0, H - 0.05f, 0), new Vector3(L, 0.1f, W), beltMat);

        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Prim(PrimitiveType.Cube, "Leg", t,
                     new Vector3(sx * (L / 2f - 0.3f), (H - 0.1f) / 2f, sz * (W / 2f - 0.05f)),
                     new Vector3(0.1f, H - 0.1f, 0.1f), steelMat);

        foreach (int sz in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Rail", t, new Vector3(0, H + 0.05f, sz * (W / 2f + 0.03f)),
                 new Vector3(L, 0.12f, 0.06f), steelMat);

        const int stripeCount = 12;
        var stripes = new Transform[stripeCount];
        for (int i = 0; i < stripeCount; i++)
        {
            float x = -L / 2f + (i + 0.5f) * L / stripeCount;
            stripes[i] = Prim(PrimitiveType.Cube, "Stripe", t, new Vector3(x, H + 0.003f, 0),
                              new Vector3(0.06f, 0.006f, W * 0.9f), stripeMat).transform;
        }

        // Drums (axis = local Y of pivot, pivot rotated so axis points along Z)
        var rotating = new System.Collections.Generic.List<Transform>();
        foreach (int sx in new[] { -1, 1 })
        {
            var pivot = Pivot("DrumPivot", t, new Vector3(sx * L / 2f, H - 0.1f, 0), new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, "Drum", pivot, Vector3.zero, new Vector3(0.2f, W / 2f, 0.2f), steelMat);
            rotating.Add(pivot);
        }

        // Motor: rotor shaft + housing at the +X end
        var rotor = Pivot("MotorRotor", t, new Vector3(L / 2f + 0.3f, H - 0.1f, 0), new Vector3(0, 0, 90));
        Prim(PrimitiveType.Cylinder, "Shaft", rotor, Vector3.zero, new Vector3(0.1f, 0.15f, 0.1f), steelMat);
        Prim(PrimitiveType.Cube, "ShaftMarker", rotor, new Vector3(0.08f, 0, 0), new Vector3(0.05f, 0.12f, 0.05f), markerMat);
        rotating.Add(rotor);
        var housing = Prim(PrimitiveType.Cube, "MotorHousing", t, new Vector3(L / 2f + 0.7f, H - 0.1f, 0), new Vector3(0.5f, 0.45f, 0.45f), motorMat);

        var boxes = new GameObject("Boxes");
        boxes.transform.SetParent(t, false);

        belt.length = L;
        belt.width = W;
        belt.surfaceHeight = H;
        belt.stripes = stripes;
        belt.rotatingParts = rotating.ToArray();
        belt.boxesRoot = boxes.transform;
        belt.boxMaterial = boxMat;

        // ---- Proximity sensor (beside the belt, near the exit) ----
        var sensorGO = new GameObject("ProximitySensor");
        sensorGO.transform.SetParent(root, false);
        float sx0 = L / 2f - 0.6f;
        Prim(PrimitiveType.Cube, "SensorPost", sensorGO.transform, new Vector3(sx0, 0.5f, -(W / 2f + 0.2f)), new Vector3(0.06f, 1.0f, 0.06f), steelMat);
        Prim(PrimitiveType.Cube, "SensorArm",  sensorGO.transform, new Vector3(sx0, 0.97f, -(W / 2f + 0.05f)), new Vector3(0.06f, 0.06f, 0.3f), steelMat);
        var head = Prim(PrimitiveType.Cube, "SensorHead", sensorGO.transform, new Vector3(sx0, 0.97f, -0.38f), new Vector3(0.14f, 0.14f, 0.08f), sensorMat);
        var sensor = sensorGO.AddComponent<ProximitySensor>();
        sensor.belt = belt;
        sensor.beltLocalX = sx0;
        sensor.indicator = head.GetComponent<Renderer>();

        // ---- Signal tower ----
        var towerGO = new GameObject("StatusLight");
        towerGO.transform.SetParent(root, false);
        float tz = W / 2f + 0.6f;
        Prim(PrimitiveType.Cylinder, "Pole", towerGO.transform, new Vector3(0, 0.6f, tz), new Vector3(0.06f, 0.6f, 0.06f), steelMat);
        var r = Prim(PrimitiveType.Sphere, "Red",    towerGO.transform, new Vector3(0, 1.7f, tz), Vector3.one * 0.18f, redMat);
        var y = Prim(PrimitiveType.Sphere, "Yellow", towerGO.transform, new Vector3(0, 1.5f, tz), Vector3.one * 0.18f, yellowMat);
        var g = Prim(PrimitiveType.Sphere, "Green",  towerGO.transform, new Vector3(0, 1.3f, tz), Vector3.one * 0.18f, greenMat);
        var light = towerGO.AddComponent<StatusLight>();
        light.red = r.GetComponent<Renderer>();
        light.yellow = y.GetComponent<Renderer>();
        light.green = g.GetComponent<Renderer>();

        // ---- Controller ----
        var ctrlGO = new GameObject("MachineController");
        ctrlGO.transform.SetParent(root, false);
        var ctrl = ctrlGO.AddComponent<MachineController>();
        ctrl.belt = belt;
        ctrl.sensor = sensor;
        ctrl.statusLight = light;

        var health = ctrlGO.AddComponent<MotorHealth>();
        health.housing = housing.GetComponent<Renderer>();
        ctrl.motorHealth = health;

        var panel = ctrlGO.AddComponent<TelemetryPanel>();
        panel.controller = ctrl;

        // ---- Camera ----
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(3.8f, 3.0f, -6.0f);
            cam.transform.LookAt(new Vector3(0f, 0.9f, 0f));
        }

        const string scenePath = "Assets/Scenes/IndustrialLine.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Industrial base scene built: " + scenePath + "  (press Play, then S / X / F / R / D / M)");
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Transform Pivot(string name, Transform parent, Vector3 pos, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        return go.transform;
    }

    static Material Mat(string name, Color c)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(path));
    }
}
