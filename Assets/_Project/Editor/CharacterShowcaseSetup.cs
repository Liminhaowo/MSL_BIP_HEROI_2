using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CharacterShowcaseSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/CharacterShowcase.unity";
    private const string PrefabsFolder = "Assets/_Project/Prefabs/Characters";
    private const string MaterialsFolder = "Assets/_Project/Materials/Characters";
    private const string ControllersFolder = "Assets/_Project/Art/Characters/Controllers";
    private const string PulsePrefabPath = "Assets/_Project/Prefabs/LightPulse.prefab";
    private const string EnemyLayerName = "Enemy";
    private const float CharacterHeight = 1.8f;

    private static readonly CharacterAssets[] Characters =
    {
        new CharacterAssets(
            "Bip",
            "Bip_Animation",
            "Meshy_AI_Cute_Explorer_Robot_20261127"),
        new CharacterAssets(
            "Arcano_Lumen",
            "Arcano_Lumen_Animation",
            "Meshy_AI_Chibi_Mage_Robot_20261030"),
        new CharacterAssets(
            "Imperador_Rubro",
            "Imperdor_Rubro_Animation",
            "Meshy_AI_Chibi_Big_Boss_Robot_20261127"),
        new CharacterAssets(
            "Sentinela_Rubra",
            "Sentinela_Rubro_Animation",
            "Meshy_AI_Evil_Chibi_Robot_20261127")
    };

    [MenuItem("BipRPG/Personagens/Criar cena de demonstracao")]
    public static void BuildCharacterShowcase()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            Debug.Log($"{ScenePath} já existe e foi preservada.");
            return;
        }

        int enemyLayer = LayerMask.NameToLayer(EnemyLayerName);
        if (enemyLayer < 0)
            throw new InvalidOperationException($"A layer {EnemyLayerName} não está configurada.");

        bool useAdditiveScene = !Application.isBatchMode;
        Scene previousScene = EditorSceneManager.GetActiveScene();
        if (useAdditiveScene && string.IsNullOrEmpty(previousScene.path))
            throw new InvalidOperationException("Salve a cena atual antes de criar a cena de demonstracao.");

        NewSceneMode sceneMode = useAdditiveScene ? NewSceneMode.Additive : NewSceneMode.Single;
        Scene showcase = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, sceneMode);
        if (!showcase.IsValid() || !showcase.isLoaded)
            throw new InvalidOperationException("Não foi possível abrir a cena de demonstração.");

        try
        {
            EditorSceneManager.SetActiveScene(showcase);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ControllersFolder);

            Dictionary<string, CharacterAssets> assets = Characters.ToDictionary(item => item.DisplayName);
            ConfigureModelImporters(Characters);
            ConfigureTextureImporters(Characters);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            Dictionary<string, Material> materials = CreateCharacterMaterials(Characters);
            Dictionary<string, AnimationClip> runClips = GetRunClips(Characters);
            Dictionary<string, AnimatorController> controllers = CreateControllers(runClips);
            GameObject spikePrefab = CreateSpikePrefab();
            GameObject corePrefab = CreateCorePrefab();

            GameObject bipPrefab = CreatePlayerPrefab(
                assets["Bip"], materials["Bip"], controllers["Bip"], enemyLayer);
            GameObject lumenPrefab = CreateDisplayPrefab(
                assets["Arcano_Lumen"], materials["Arcano_Lumen"]);
            GameObject sentinelPrefab = CreateSentinelPrefab(
                assets["Sentinela_Rubra"],
                materials["Sentinela_Rubra"],
                controllers["Sentinela_Rubra"]);
            GameObject bossPrefab = CreateBossPrefab(
                assets["Imperador_Rubro"],
                materials["Imperador_Rubro"],
                controllers["Imperador_Rubro"],
                spikePrefab,
                sentinelPrefab,
                corePrefab);

            CreateArena();
            GameObject player = InstantiatePrefab(bipPrefab, showcase, new Vector3(0f, 0f, -12f));
            GameObject lumen = InstantiatePrefab(lumenPrefab, showcase, new Vector3(-5f, 0f, -5f));
            GameObject sentinelLeft = InstantiatePrefab(sentinelPrefab, showcase, new Vector3(-7f, 0f, 4f));
            GameObject sentinelRight = InstantiatePrefab(sentinelPrefab, showcase, new Vector3(7f, 0f, 4f));
            GameObject boss = InstantiatePrefab(bossPrefab, showcase, new Vector3(0f, 0f, 14f));

            ConfigurePlayerSceneObject(player, enemyLayer);
            ConfigureLumenSceneObject(lumen);
            ConfigureSentinelSceneObject(sentinelLeft, player.transform, -7f);
            ConfigureSentinelSceneObject(sentinelRight, player.transform, 7f);
            ConfigureBossSceneObject(boss, player.transform, spikePrefab, sentinelPrefab, corePrefab);
            CreateCamera(player);
            CreateNavMeshSurface();

            EditorSceneManager.MarkSceneDirty(showcase);
            if (!EditorSceneManager.SaveScene(showcase, ScenePath))
                throw new IOException($"Falha ao salvar {ScenePath}.");

            Revision22Setup.EnsureShowcaseNavigation();
            if (showcase.isDirty && !EditorSceneManager.SaveScene(showcase))
                throw new IOException($"Falha ao salvar navegação de {ScenePath}.");

            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Cena de personagens criada em {ScenePath}. A cena original não foi alterada.");
        }
        finally
        {
            if (useAdditiveScene && showcase.IsValid() && showcase.isLoaded)
            {
                if (previousScene.IsValid() && previousScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(showcase, true);
            }
        }
    }

    private static void ConfigureModelImporters(IEnumerable<CharacterAssets> characters)
    {
        foreach (CharacterAssets character in characters)
        {
            ModelImporter baseImporter = GetModelImporter(character.BaseModelPath);
            ModelImporterAnimationType rigType = baseImporter.animationType;
            if (rigType != ModelImporterAnimationType.Human &&
                rigType != ModelImporterAnimationType.Generic)
            {
                throw new InvalidOperationException(
                    $"Tipo de rig {rigType} não suportado em {character.BaseModelPath}.");
            }

            baseImporter.importAnimation = false;
            if (rigType == ModelImporterAnimationType.Human)
                baseImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            baseImporter.SaveAndReimport();

            Avatar sourceAvatar = rigType == ModelImporterAnimationType.Human
                ? GetAvatar(character.BaseModelPath)
                : null;
            ModelImporter animationImporter = GetModelImporter(character.AnimationModelPath);
            animationImporter.animationType = rigType;
            animationImporter.importAnimation = true;
            bool copyAvatarFromBase = sourceAvatar != null && sourceAvatar.isValid && sourceAvatar.isHuman;
            if (copyAvatarFromBase)
            {
                animationImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                animationImporter.sourceAvatar = sourceAvatar;
            }
            else if (rigType == ModelImporterAnimationType.Human)
            {
                animationImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                animationImporter.sourceAvatar = null;
            }
            else
            {
                animationImporter.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                animationImporter.sourceAvatar = null;
            }

            ModelImporterClipAnimation[] clips = animationImporter.defaultClipAnimations;
            if (clips.Length == 0)
                throw new InvalidOperationException($"Nenhuma animação foi encontrada em {character.AnimationModelPath}.");

            foreach (ModelImporterClipAnimation clip in clips)
                clip.loopTime = true;
            animationImporter.clipAnimations = clips;
            animationImporter.SaveAndReimport();

            if (rigType == ModelImporterAnimationType.Human)
            {
                Avatar configuredAvatar = copyAvatarFromBase
                    ? sourceAvatar
                    : GetAvatar(character.AnimationModelPath);
                if (configuredAvatar == null || !configuredAvatar.isValid || !configuredAvatar.isHuman)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível configurar um Avatar Humanoid válido para {character.DisplayName}.");
                }
            }
        }
    }

    private static void ConfigureTextureImporters(IEnumerable<CharacterAssets> characters)
    {
        foreach (CharacterAssets character in characters)
        {
            ConfigureTextureImporter(character.AlbedoPath, TextureImporterType.Default, true, false);
            ConfigureTextureImporter(character.NormalPath, TextureImporterType.NormalMap, false, false);
            ConfigureTextureImporter(character.MetallicPath, TextureImporterType.Default, false, false);
            ConfigureTextureImporter(character.RoughnessPath, TextureImporterType.Default, false, false);
        }
    }

    private static void ConfigureTextureImporter(
        string path,
        TextureImporterType textureType,
        bool srgb,
        bool readable)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            throw new FileNotFoundException($"Não foi possível importar a textura {path}.");

        if (importer.textureType == textureType &&
            importer.sRGBTexture == srgb &&
            importer.isReadable == readable)
            return;

        importer.textureType = textureType;
        importer.sRGBTexture = srgb;
        importer.isReadable = readable;
        importer.SaveAndReimport();
    }

    private static Dictionary<string, Material> CreateCharacterMaterials(IEnumerable<CharacterAssets> characters)
    {
        Dictionary<string, Material> materials = new Dictionary<string, Material>();
        foreach (CharacterAssets character in characters)
        {
            string packedPath = $"{MaterialsFolder}/{character.DisplayName}_MetallicSmoothness.png";
            CreateMetallicSmoothnessMap(character, packedPath);

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(character.AlbedoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(character.NormalPath);
            Texture2D metallicSmoothness = AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath);
            if (albedo == null || normal == null || metallicSmoothness == null)
                throw new InvalidOperationException($"Mapas de textura incompletos para {character.DisplayName}.");

            Material material = GetOrCreateMaterial($"{MaterialsFolder}/{character.DisplayName}.mat");
            material.SetTexture("_BaseMap", albedo);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.SetTexture("_MetallicGlossMap", metallicSmoothness);
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            materials.Add(character.DisplayName, material);
        }
        return materials;
    }

    private static void CreateMetallicSmoothnessMap(CharacterAssets character, string outputPath)
    {
        TextureImporter metallicImporter = AssetImporter.GetAtPath(character.MetallicPath) as TextureImporter;
        TextureImporter roughnessImporter = AssetImporter.GetAtPath(character.RoughnessPath) as TextureImporter;
        if (metallicImporter == null || roughnessImporter == null)
            throw new InvalidOperationException($"Não foi possível abrir mapas PBR para {character.DisplayName}.");

        bool metallicWasReadable = metallicImporter.isReadable;
        bool roughnessWasReadable = roughnessImporter.isReadable;
        try
        {
            if (!metallicWasReadable)
            {
                metallicImporter.isReadable = true;
                metallicImporter.SaveAndReimport();
            }
            if (!roughnessWasReadable)
            {
                roughnessImporter = AssetImporter.GetAtPath(character.RoughnessPath) as TextureImporter;
                roughnessImporter.isReadable = true;
                roughnessImporter.SaveAndReimport();
            }

            Texture2D metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(character.MetallicPath);
            Texture2D roughness = AssetDatabase.LoadAssetAtPath<Texture2D>(character.RoughnessPath);
            if (metallic == null || roughness == null || !metallic.isReadable || !roughness.isReadable)
                throw new InvalidOperationException($"Mapas PBR não puderam ser lidos para {character.DisplayName}.");

            Color32[] metallicPixels = metallic.GetPixels32();
            Color32[] roughnessPixels = roughness.GetPixels32();
            Color32[] packedPixels = new Color32[metallicPixels.Length];
            for (int y = 0; y < metallic.height; y++)
            {
                int roughY = Mathf.Min(roughness.height - 1, y * roughness.height / metallic.height);
                for (int x = 0; x < metallic.width; x++)
                {
                    int roughX = Mathf.Min(roughness.width - 1, x * roughness.width / metallic.width);
                    int index = y * metallic.width + x;
                    byte metal = metallicPixels[index].r;
                    byte smoothness = (byte)(255 - roughnessPixels[roughY * roughness.width + roughX].r);
                    packedPixels[index] = new Color32(metal, metal, metal, smoothness);
                }
            }

            Texture2D packed = new Texture2D(metallic.width, metallic.height, TextureFormat.RGBA32, false, true);
            packed.SetPixels32(packedPixels);
            packed.Apply(false, false);
            string fullOutputPath = Path.GetFullPath(outputPath);
            File.WriteAllBytes(fullOutputPath, packed.EncodeToPNG());
            Object.DestroyImmediate(packed);
            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
            ConfigureTextureImporter(outputPath, TextureImporterType.Default, false, false);
        }
        finally
        {
            metallicImporter = AssetImporter.GetAtPath(character.MetallicPath) as TextureImporter;
            roughnessImporter = AssetImporter.GetAtPath(character.RoughnessPath) as TextureImporter;
            if (metallicImporter != null && metallicImporter.isReadable != metallicWasReadable)
            {
                metallicImporter.isReadable = metallicWasReadable;
                metallicImporter.SaveAndReimport();
            }
            if (roughnessImporter != null && roughnessImporter.isReadable != roughnessWasReadable)
            {
                roughnessImporter.isReadable = roughnessWasReadable;
                roughnessImporter.SaveAndReimport();
            }
        }
    }

    private static Dictionary<string, AnimationClip> GetRunClips(IEnumerable<CharacterAssets> characters)
    {
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (CharacterAssets character in characters)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(character.AnimationModelPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(candidate => !candidate.name.StartsWith("__", StringComparison.Ordinal));
            if (clip == null)
                throw new InvalidOperationException($"Nenhum clip de animação utilizável foi encontrado para {character.DisplayName}.");
            clips.Add(character.DisplayName, clip);
        }
        return clips;
    }

    private static Dictionary<string, AnimatorController> CreateControllers(
        IReadOnlyDictionary<string, AnimationClip> runClips)
    {
        Dictionary<string, AnimatorController> controllers = new Dictionary<string, AnimatorController>();
        controllers.Add("Bip", CreateLocomotionController("Bip", runClips["Bip"], true));
        controllers.Add("Sentinela_Rubra", CreateLocomotionController("Sentinela_Rubra", runClips["Sentinela_Rubra"], false));
        controllers.Add("Imperador_Rubro", CreateBossController(runClips["Imperador_Rubro"]));
        return controllers;
    }

    private static AnimatorController CreateLocomotionController(
        string characterName,
        AnimationClip runClip,
        bool includeMelee)
    {
        string path = $"{ControllersFolder}/{characterName}.controller";
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null)
            return existing;
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        if (includeMelee)
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.AddState("Idle");
        AnimatorState run = machine.AddState("Run");
        run.motion = runClip;
        machine.defaultState = idle;
        AddSpeedTransition(idle, run, AnimatorConditionMode.Greater, 0.1f);
        AddSpeedTransition(run, idle, AnimatorConditionMode.Less, 0.1f);

        if (includeMelee)
        {
            AnimatorState attack = machine.AddState("Melee");
            attack.motion = runClip;
            attack.speed = 0.65f;
            attack.AddStateMachineBehaviour<PlayerMeleeHitStateBehaviour>();
            AnimatorStateTransition enterAttack = machine.AddAnyStateTransition(attack);
            enterAttack.hasExitTime = false;
            enterAttack.duration = 0.05f;
            enterAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            AnimatorStateTransition finishAttack = attack.AddTransition(idle);
            finishAttack.hasExitTime = true;
            finishAttack.exitTime = 0.2f;
            finishAttack.duration = 0.05f;
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimatorController CreateBossController(AnimationClip runClip)
    {
        string path = $"{ControllersFolder}/Imperador_Rubro.controller";
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null)
            return existing;
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        string[] triggers = { "Awaken", "Strike", "Charge", "Stunned", "Roar", "Slam", "Summon", "Death" };
        foreach (string trigger in triggers)
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = machine.AddState("Idle");
        AnimatorState run = machine.AddState("Run");
        run.motion = runClip;
        machine.defaultState = idle;
        AddSpeedTransition(idle, run, AnimatorConditionMode.Greater, 0.1f);
        AddSpeedTransition(run, idle, AnimatorConditionMode.Less, 0.1f);

        foreach (string trigger in triggers)
        {
            AnimatorState state = machine.AddState(trigger);
            AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.05f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);

            if (trigger != "Death")
            {
                AnimatorStateTransition exit = state.AddTransition(idle);
                exit.hasExitTime = true;
                exit.exitTime = 0.9f;
                exit.duration = 0.05f;
            }
        }

        Debug.LogWarning(
            "O pacote de personagens contém apenas animações de corrida; os estados de ataque do boss ficam sem clipe específico.");
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddSpeedTransition(
        AnimatorState from,
        AnimatorState to,
        AnimatorConditionMode mode,
        float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        transition.AddCondition(mode, threshold, "Speed");
    }

    private static GameObject CreatePlayerPrefab(
        CharacterAssets character,
        Material material,
        AnimatorController animatorController,
        int enemyLayer)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Bip.prefab");
        if (existing != null)
            return existing;
        GameObject root = CreateCharacterPrefabRoot(character, material, animatorController);
        Animator animator = root.GetComponentInChildren<Animator>();
        Bounds bounds = GetCharacterBounds(root);

        CharacterController characterController = root.AddComponent<CharacterController>();
        characterController.height = Mathf.Max(1f, bounds.size.y);
        characterController.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.25f, 0.2f, 0.45f);
        characterController.center = bounds.center;
        characterController.skinWidth = Mathf.Max(0.01f, characterController.radius * 0.1f);

        Health health = root.AddComponent<Health>();
        health.maxHealth = 100;

        PlayerMovement movement = root.AddComponent<PlayerMovement>();
        movement.animator = animator;

        PlayerCombat combat = root.AddComponent<PlayerCombat>();
        root.AddComponent<LightBeam>();
        combat.animator = animator;
        combat.enemyLayers = 1 << enemyLayer;
        combat.lightPulsePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PulsePrefabPath);
        if (combat.lightPulsePrefab == null)
            throw new FileNotFoundException($"Prefab de Pulso de Luz ausente: {PulsePrefabPath}.");

        Transform hitPoint = CreateChild(root.transform, "HitPoint", new Vector3(0f, bounds.center.y, bounds.extents.z + 0.3f));
        Transform firePoint = CreateChild(root.transform, "FirePoint", new Vector3(0f, bounds.center.y, bounds.extents.z + 0.25f));
        combat.hitPoint = hitPoint;
        combat.firePoint = firePoint;
        root.AddComponent<CharacterShowcaseBootstrap>();
        root.tag = "Player";
        SetLayerRecursively(root, LayerMask.NameToLayer("Player"));

        return SavePrefab(root, $"{PrefabsFolder}/Bip.prefab");
    }

    private static GameObject CreateDisplayPrefab(CharacterAssets character, Material material)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Arcano_Lumen.prefab");
        if (existing != null)
            return existing;
        GameObject root = CreateCharacterPrefabRoot(character, material, null);
        return SavePrefab(root, $"{PrefabsFolder}/Arcano_Lumen.prefab");
    }

    private static GameObject CreateSentinelPrefab(
        CharacterAssets character,
        Material material,
        AnimatorController animatorController)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/SentinelaRubra.prefab");
        if (existing != null)
            return existing;
        GameObject root = CreateCharacterPrefabRoot(character, material, animatorController);
        Animator animator = root.GetComponentInChildren<Animator>();
        Bounds bounds = GetCharacterBounds(root);
        AddEnemyCollider(root, bounds);

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        ConfigureAgent(agent, bounds, 2f, 1.5f);
        Health health = root.AddComponent<Health>();
        health.maxHealth = 120;
        root.AddComponent<DisableOnDeath>();
        SentinelAI ai = root.AddComponent<SentinelAI>();
        ai.animator = animator;
        root.AddComponent<SentinelHealthDisplay>();
        SetLayerRecursively(root, LayerMask.NameToLayer(EnemyLayerName));
        return SavePrefab(root, $"{PrefabsFolder}/SentinelaRubra.prefab");
    }

    private static GameObject CreateBossPrefab(
        CharacterAssets character,
        Material material,
        AnimatorController animatorController,
        GameObject spikePrefab,
        GameObject sentinelPrefab,
        GameObject corePrefab)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Imperador_Rubro.prefab");
        if (existing != null)
            return existing;
        GameObject root = CreateCharacterPrefabRoot(character, material, animatorController);
        Animator animator = root.GetComponentInChildren<Animator>();
        Bounds bounds = GetCharacterBounds(root);
        AddEnemyCollider(root, bounds);

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        ConfigureAgent(agent, bounds, 3.5f, 3.5f);
        agent.angularSpeed = 360f;
        Health health = root.AddComponent<Health>();
        health.maxHealth = 1500;
        BossController boss = root.AddComponent<BossController>();
        root.AddComponent<BossTelegraph>();
        boss.animator = animator;
        boss.health = health;
        boss.agent = agent;
        boss.spikeMarkerPrefab = spikePrefab;
        boss.sentinelPrefab = sentinelPrefab;
        boss.corePrefab = corePrefab;
        Revision21Setup.ConfigureBossDimensions(root, CharacterHeight);
        SetLayerRecursively(root, LayerMask.NameToLayer(EnemyLayerName));
        return SavePrefab(root, $"{PrefabsFolder}/Imperador_Rubro.prefab");
    }

    private static GameObject CreateCharacterPrefabRoot(
        CharacterAssets character,
        Material material,
        AnimatorController animatorController)
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(character.BaseModelPath);
        if (modelAsset == null)
            throw new FileNotFoundException($"Modelo FBX ausente: {character.BaseModelPath}.");

        GameObject root = new GameObject(character.DisplayName);
        GameObject model = PrefabUtility.InstantiatePrefab(modelAsset, SceneManager.GetActiveScene()) as GameObject;
        if (model == null)
            throw new InvalidOperationException($"Não foi possível instanciar {character.BaseModelPath}.");

        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        Bounds initialBounds = GetRendererBounds(model);
        if (initialBounds.size.y < 0.01f)
            throw new InvalidOperationException($"O modelo {character.DisplayName} não possui altura válida.");

        float scale = CharacterHeight / initialBounds.size.y;
        model.transform.localScale = Vector3.one * scale;
        Bounds bounds = GetRendererBounds(model);
        model.transform.localPosition = new Vector3(0f, -bounds.min.y, 0f);

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] assignedMaterials = renderer.sharedMaterials;
            for (int i = 0; i < assignedMaterials.Length; i++)
                assignedMaterials[i] = material;
            renderer.sharedMaterials = assignedMaterials;
        }

        if (animatorController != null)
        {
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = model.AddComponent<Animator>();
            animator.avatar = GetAvatar(character.BaseModelPath) ?? GetAvatar(character.AnimationModelPath);
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        return root;
    }

    private static GameObject CreateSpikePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/SpikeMarker.prefab");
        if (existing != null)
            return existing;
        Material material = GetOrCreateSolidMaterial(
            $"{MaterialsFolder}/SpikeWarning.mat",
            new Color(0.9f, 0.03f, 0.04f),
            new Color(0.25f, 0.01f, 0.01f));

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "SpikeMarker";
        marker.transform.localScale = new Vector3(2f, 0.08f, 2f);
        marker.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(marker.GetComponent<Collider>());

        GameObject spikes = new GameObject("Spikes");
        spikes.transform.SetParent(marker.transform, false);
        spikes.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        Vector3[] offsets =
        {
            new Vector3(-0.4f, 0.35f, -0.4f), new Vector3(0.4f, 0.35f, -0.4f),
            new Vector3(-0.4f, 0.35f, 0.4f), new Vector3(0.4f, 0.35f, 0.4f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spike.name = $"Spike_{i + 1}";
            spike.transform.SetParent(spikes.transform, false);
            spike.transform.localPosition = offsets[i];
            spike.transform.localScale = new Vector3(0.12f, 0.38f, 0.12f);
            spike.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(spike.GetComponent<Collider>());
        }
        spikes.SetActive(false);
        SpikeMarker spikeMarker = marker.AddComponent<SpikeMarker>();
        spikeMarker.spikesVisual = spikes;
        return SavePrefab(marker, $"{PrefabsFolder}/SpikeMarker.prefab");
    }

    private static GameObject CreateCorePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Nucleo.prefab");
        if (existing != null)
            return existing;
        Material material = GetOrCreateSolidMaterial(
            $"{MaterialsFolder}/Nucleo.mat",
            Color.cyan,
            Color.cyan * 1.5f);
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Nucleo";
        core.transform.localScale = Vector3.one * 0.65f;
        core.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(core.GetComponent<Collider>());
        return SavePrefab(core, $"{PrefabsFolder}/Nucleo.prefab");
    }

    private static void CreateArena()
    {
        Material floorMaterial = GetOrCreateSolidMaterial(
            $"{MaterialsFolder}/ArenaFloor.mat",
            new Color(0.16f, 0.19f, 0.23f),
            Color.black);
        Material wallMaterial = GetOrCreateSolidMaterial(
            $"{MaterialsFolder}/ArenaWall.mat",
            new Color(0.24f, 0.18f, 0.15f),
            Color.black);

        CreatePrimitive("ArenaFloor", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 40f), floorMaterial);
        CreatePrimitive("NorthWall", PrimitiveType.Cube, new Vector3(0f, 1.5f, 20f), new Vector3(40f, 3f, 0.5f), wallMaterial);
        CreatePrimitive("SouthWall", PrimitiveType.Cube, new Vector3(0f, 1.5f, -20f), new Vector3(40f, 3f, 0.5f), wallMaterial);
        CreatePrimitive("EastWall", PrimitiveType.Cube, new Vector3(20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wallMaterial);
        CreatePrimitive("WestWall", PrimitiveType.Cube, new Vector3(-20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), wallMaterial);

        GameObject lightObject = new GameObject("ShowcaseDirectionalLight");
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(0.84f, 0.9f, 1f);
        light.shadows = LightShadows.Soft;
    }

    private static GameObject CreatePrimitive(
        string name,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject instance = GameObject.CreatePrimitive(type);
        instance.name = name;
        instance.transform.position = position;
        instance.transform.localScale = scale;
        Renderer renderer = instance.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
        return instance;
    }

    private static void ConfigurePlayerSceneObject(GameObject player, int enemyLayer)
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        if (movement == null || combat == null)
            throw new InvalidOperationException("O prefab do Bip não contém PlayerMovement e PlayerCombat.");
        movement.cam = null;
        combat.enemyLayers = 1 << enemyLayer;
        combat.pulseCooldown = 0.5f;
        combat.pulseSpeed = 18f;
    }

    private static void ConfigureLumenSceneObject(GameObject lumen)
    {
        lumen.name = "Arcano_Lumen";
    }

    private static void ConfigureSentinelSceneObject(GameObject sentinel, Transform player, float side)
    {
        SentinelAI ai = sentinel.GetComponent<SentinelAI>();
        if (ai == null)
            throw new InvalidOperationException("O prefab da Sentinela Rubra não contém SentinelAI.");
        ai.player = player;
        ai.patrolPoints = new[]
        {
            CreateWaypoint($"Sentinel_{side}_Waypoint_A", new Vector3(side + Mathf.Sign(side) * 2f, 0f, 1f)),
            CreateWaypoint($"Sentinel_{side}_Waypoint_B", new Vector3(side - Mathf.Sign(side) * 2f, 0f, 8f))
        };
    }

    private static Transform CreateWaypoint(string name, Vector3 position)
    {
        GameObject waypoint = new GameObject(name);
        waypoint.transform.position = position;
        return waypoint.transform;
    }

    private static void ConfigureBossSceneObject(
        GameObject bossObject,
        Transform player,
        GameObject spikePrefab,
        GameObject sentinelPrefab,
        GameObject corePrefab)
    {
        BossController boss = bossObject.GetComponent<BossController>();
        if (boss == null)
            throw new InvalidOperationException("O prefab do Imperador Rubro não contém BossController.");

        boss.player = player;
        boss.spikeMarkerPrefab = spikePrefab;
        boss.sentinelPrefab = sentinelPrefab;
        boss.corePrefab = corePrefab;
        boss.wakeUp = false;
        boss.summonPoints = new[]
        {
            CreateWaypoint("BossSummonPoint_Left", bossObject.transform.position + new Vector3(-4f, 0f, -3f)),
            CreateWaypoint("BossSummonPoint_Right", bossObject.transform.position + new Vector3(4f, 0f, -3f))
        };
    }

    private static void CreateCamera(GameObject player)
    {
        GameObject cameraObject = new GameObject("ShowcaseCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 2.4f, -5.5f);
        cameraObject.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 55f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 200f;
        cameraObject.AddComponent<AudioListener>();
        player.GetComponent<PlayerMovement>().cam = cameraObject.transform;
    }

    private static void CreateNavMeshSurface()
    {
        Type surfaceType = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
            .FirstOrDefault(type => type.FullName == "Unity.AI.Navigation.NavMeshSurface");
        if (surfaceType == null)
            throw new InvalidOperationException("AI Navigation não está carregado; a NavMesh da cena não pode ser criada.");

        GameObject surfaceObject = new GameObject("NavMeshSurface");
        Component surface = surfaceObject.AddComponent(surfaceType);
        SetEnumMember(surface, "collectObjects", "Volume");
        SetVectorMember(surface, "center", new Vector3(0f, 1f, 0f));
        SetVectorMember(surface, "size", new Vector3(40f, 5f, 40f));
        SetMember(surface, "layerMask", (LayerMask)1);
        SetEnumMember(surface, "useGeometry", "PhysicsColliders");

        MethodInfo build = surfaceType.GetMethod("BuildNavMesh", BindingFlags.Public | BindingFlags.Instance);
        if (build == null)
            throw new MissingMethodException(surfaceType.FullName, "BuildNavMesh");
        build.Invoke(surface, null);
    }

    private static void SetEnumMember(Component component, string memberName, string value)
    {
        MemberInfo member = FindMember(component.GetType(), memberName);
        Type memberType = member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;
        object parsed = Enum.Parse(memberType, value);
        SetMember(component, memberName, parsed);
    }

    private static void SetVectorMember(Component component, string memberName, Vector3 value)
    {
        SetMember(component, memberName, value);
    }

    private static void SetMember(Component component, string memberName, object value)
    {
        MemberInfo member = FindMember(component.GetType(), memberName);
        if (member is PropertyInfo property)
            property.SetValue(component, value);
        else
            ((FieldInfo)member).SetValue(component, value);
    }

    private static MemberInfo FindMember(Type type, string memberName)
    {
        MemberInfo member = (MemberInfo)type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance) ??
                            type.GetField(memberName, BindingFlags.Public | BindingFlags.Instance);
        if (member == null)
            throw new MissingMemberException(type.FullName, memberName);
        return member;
    }

    private static void AddEnemyCollider(GameObject root, Bounds bounds)
    {
        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.direction = 1;
        collider.height = Mathf.Max(1f, bounds.size.y);
        collider.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.3f, 0.25f, 0.7f);
        collider.center = bounds.center;
    }

    private static void ConfigureAgent(NavMeshAgent agent, Bounds bounds, float speed, float stoppingDistance)
    {
        agent.speed = speed;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = stoppingDistance;
        agent.radius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.3f, 0.3f, 0.7f);
        agent.height = Mathf.Max(1f, bounds.size.y);
    }

    private static GameObject InstantiatePrefab(GameObject prefab, Scene scene, Vector3 position)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance == null)
            throw new InvalidOperationException($"Não foi possível instanciar o prefab {prefab.name} na cena.");
        instance.transform.position = position;
        return instance;
    }

    private static Transform CreateChild(Transform parent, string name, Vector3 localPosition)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        return child.transform;
    }

    private static Bounds GetCharacterBounds(GameObject root)
    {
        return GetRendererBounds(root);
    }

    private static Bounds GetRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            throw new InvalidOperationException($"Nenhum Renderer foi encontrado em {root.name}.");
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (layer < 0)
            throw new InvalidOperationException("Uma das layers de personagem não está configurada.");
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        if (savedPrefab == null)
            throw new IOException($"Não foi possível salvar o prefab {path}.");
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static Material GetOrCreateMaterial(string path)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("O shader Universal Render Pipeline/Lit não foi encontrado.");
        material = new Material(shader);
        material.name = Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material GetOrCreateSolidMaterial(string path, Color color, Color emission)
    {
        Material material = GetOrCreateMaterial(path);
        material.SetColor("_BaseColor", color);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Avatar GetAvatar(string modelPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(modelPath)
            .OfType<Avatar>()
            .FirstOrDefault(avatar => avatar.isValid && avatar.isHuman);
    }

    private static ModelImporter GetModelImporter(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
            throw new FileNotFoundException($"Não foi possível abrir o modelo {path}.");
        return importer;
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == scenePath))
            return;
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private sealed class CharacterAssets
    {
        private readonly string assetFolder;
        private readonly string filenameStem;

        public string DisplayName { get; }
        public string BaseModelPath => $"{assetFolder}/{filenameStem}_character_unity_humanoid.fbx";
        public string AnimationModelPath => $"{assetFolder}/{filenameStem}_animated_unity_humanoid_Running.fbx";
        public string AlbedoPath => $"{assetFolder}/{filenameStem}_animated_unity_humanoid_Running.png";
        public string MetallicPath => $"{assetFolder}/{filenameStem}_animated_unity_humanoid_Running_metallic.png";
        public string NormalPath => $"{assetFolder}/{filenameStem}_animated_unity_humanoid_Running_normal.png";
        public string RoughnessPath => $"{assetFolder}/{filenameStem}_animated_unity_humanoid_Running_roughness.png";

        public CharacterAssets(string displayName, string sourceFolder, string filenameStem)
        {
            DisplayName = displayName;
            assetFolder = $"Assets/_Project/Art/Characters/FBX_Animados/{sourceFolder}";
            this.filenameStem = filenameStem;
        }
    }
}
