using UnityEngine;

public sealed class AetherMenuStage : MonoBehaviour
{
    [Header("Apresentação")]
    public float rotationSpeed = 8f;
    public float initialFacingYaw = 180f;

    private const int StageLayer = 5;
    private GameObject stage;
    private Transform modelPivot;
    private Camera stageCamera;
    private RenderTexture texture;
    private Material platformMaterial;
    private Material accentMaterial;
    private Material particleMaterial;
    private Texture2D particleTexture;
    public Texture Texture => texture;

    public bool Initialize(Transform source)
    {
        if (source == null) return false;
        Transform sourceModel = source.Find("Model");
        if (sourceModel == null) return false;

        stage = new GameObject("Apresentação isolada do menu");
        stage.transform.SetParent(transform, false);
        stage.transform.position = new Vector3(1000f, 1000f, 1000f);
        modelPivot = new GameObject("Rotação visual").transform;
        modelPivot.SetParent(stage.transform, false);
        GameObject model = Instantiate(sourceModel.gameObject, modelPivot, false);
        model.name = "Bip visual";
        modelPivot.localRotation = Quaternion.Euler(0f, initialFacingYaw, 0f);
        foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = StageLayer;
        foreach (Behaviour component in model.GetComponentsInChildren<Behaviour>(true)) component.enabled = false;
        foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        AlignPresentationToPlatform(model);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            platformMaterial = new Material(shader);
            platformMaterial.SetColor("_BaseColor", new Color(0.045f, 0.10f, 0.14f));
            platformMaterial.SetFloat("_Metallic", 0.6f);
            accentMaterial = new Material(shader);
            accentMaterial.SetColor("_BaseColor", new Color(0.08f, 0.8f, 1f));
            accentMaterial.EnableKeyword("_EMISSION");
            accentMaterial.SetColor("_EmissionColor", new Color(0.02f, 0.6f, 0.9f));
        }
        CreatePlatform();
        CreateBackdrop();
        CreateAmbientParticles();

        GameObject cameraObject = new GameObject("Câmera da apresentação");
        cameraObject.transform.SetParent(stage.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.2f, -4.4f);
        cameraObject.transform.LookAt(stage.transform.position + Vector3.up * 0.65f);
        stageCamera = cameraObject.AddComponent<Camera>();
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color(0.015f, 0.04f, 0.07f, 1f);
        stageCamera.cullingMask = 1 << StageLayer;
        stageCamera.nearClipPlane = 0.1f;
        stageCamera.farClipPlane = 15f;
        stageCamera.fieldOfView = 30f;
        texture = new RenderTexture(768, 1024, 24) { name = "Apresentação Bip" };
        stageCamera.targetTexture = texture;
        AddLight(new Vector3(-2f, 2.8f, -2f), new Color(0.6f, 0.85f, 1f), 14f);
        AddLight(new Vector3(2f, 1.8f, 1f), new Color(0.1f, 0.8f, 1f), 10f);
        return true;
    }

    private void AlignPresentationToPlatform(GameObject model)
    {
        float lowest = float.PositiveInfinity;
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = new Mesh();
            renderer.BakeMesh(mesh);
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 stagePoint = stage.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
                lowest = Mathf.Min(lowest, stagePoint.y);
            }
            Destroy(mesh);
        }
        if (!float.IsInfinity(lowest))
            model.transform.localPosition += Vector3.up * (-0.02f - lowest);
    }

    public void SetVisible(bool visible)
    {
        if (stage != null) stage.SetActive(visible);
    }

    private void Update()
    {
        if (stage != null && stage.activeSelf && modelPivot != null)
            modelPivot.Rotate(Vector3.up, rotationSpeed * Time.unscaledDeltaTime, Space.Self);
    }

    private void CreatePlatform()
    {
        GameObject baseObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseObject.name = "Plataforma tecnológica";
        baseObject.layer = StageLayer;
        baseObject.transform.SetParent(stage.transform, false);
        baseObject.transform.localPosition = new Vector3(0f, -0.12f, 0f);
        baseObject.transform.localScale = new Vector3(2.1f, 0.1f, 2.1f);
        baseObject.GetComponent<Collider>().enabled = false;
        if (platformMaterial != null) baseObject.GetComponent<Renderer>().sharedMaterial = platformMaterial;

        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f;
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Marca de energia";
            marker.layer = StageLayer;
            marker.transform.SetParent(stage.transform, false);
            marker.transform.localPosition = new Vector3(Mathf.Sin(angle) * 0.85f, -0.01f, Mathf.Cos(angle) * 0.85f);
            marker.transform.localRotation = Quaternion.Euler(0f, i * 30f, 0f);
            marker.transform.localScale = new Vector3(0.07f, 0.018f, 0.22f);
            marker.GetComponent<Collider>().enabled = false;
            if (accentMaterial != null) marker.GetComponent<Renderer>().sharedMaterial = accentMaterial;
        }
    }

    private void AddLight(Vector3 position, Color color, float intensity)
    {
        GameObject lightObject = new GameObject("Luz da apresentação");
        lightObject.transform.SetParent(stage.transform, false);
        lightObject.transform.localPosition = position;
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = 8f;
        light.cullingMask = 1 << StageLayer;
    }

    private void CreateBackdrop()
    {
        StageBox("Painel de fundo", new Vector3(0f, 1.7f, 2.2f), new Vector3(5f, 4f, 0.15f), platformMaterial);
        foreach (float x in new[] { -1.7f, -1.05f, 1.05f, 1.7f })
        {
            StageBox("Estrutura do hangar", new Vector3(x, 1.5f, 1.8f), new Vector3(0.18f, 3f, 0.25f), platformMaterial);
            StageBox("Condutor de luz", new Vector3(x, 1.55f, 1.63f), new Vector3(0.025f, 1.8f, 0.025f), accentMaterial);
        }
        StageBox("Viga do hangar", new Vector3(0f, 2.8f, 1.65f), new Vector3(4f, 0.16f, 0.25f), platformMaterial);
        StageBox("Luz superior", new Vector3(0f, 2.65f, 1.5f), new Vector3(2.1f, 0.025f, 0.025f), accentMaterial);
    }

    private void CreateAmbientParticles()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) return;
        particleMaterial = new Material(shader) { name = "Partículas do menu", renderQueue = 3000 };
        particleMaterial.SetFloat("_Surface", 1f);
        particleMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        particleMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        particleMaterial.SetFloat("_ZWrite", 0f);
        particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        particleTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Brilho suave do menu", wrapMode = TextureWrapMode.Clamp };
        Color32[] pixels = new Color32[32 * 32];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float dx = (x - 15.5f) / 15.5f;
            float dy = (y - 15.5f) / 15.5f;
            float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            pixels[y * 32 + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(glow * glow * 255f));
        }
        particleTexture.SetPixels32(pixels);
        particleTexture.Apply(false, true);
        particleMaterial.SetTexture("_BaseMap", particleTexture);
        GameObject particles = new GameObject("Energia ambiente do menu");
        particles.layer = StageLayer;
        particles.transform.SetParent(stage.transform, false);
        particles.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        ParticleSystem system = particles.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main;
        main.useUnscaledTime = true;
        main.loop = true;
        main.startLifetime = 2.5f;
        main.startSpeed = 0.08f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
        main.startColor = new Color(0.28f, 0.85f, 1f, 0.55f);
        main.maxParticles = 36;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 9f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.3f;
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        system.Play();
    }

    private void StageBox(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.layer = StageLayer;
        item.transform.SetParent(stage.transform, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        item.GetComponent<Collider>().enabled = false;
        if (material != null) item.GetComponent<Renderer>().sharedMaterial = material;
    }

    private void OnDestroy()
    {
        if (stageCamera != null) stageCamera.targetTexture = null;
        if (texture != null) { texture.Release(); Destroy(texture); }
        if (platformMaterial != null) Destroy(platformMaterial);
        if (accentMaterial != null) Destroy(accentMaterial);
        if (particleMaterial != null) Destroy(particleMaterial);
        if (particleTexture != null) Destroy(particleTexture);
    }
}
