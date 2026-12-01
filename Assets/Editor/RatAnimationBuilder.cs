using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class RatAnimationBuilder
{
    private const string FramesFolder = "Assets/Sprits/Rat/160x160/frames";
    private const string AnimationsFolder = "Assets/Sprits/Rat/Animations";
    private const string ControllerPath = AnimationsFolder + "/Rat.controller";
    private const float FrameRate = 10f;
    private const float PixelsPerUnit = 64f;
    private static readonly Vector2 CustomPivot = new Vector2(0.5f, 0.2f);

    [MenuItem("Tools/Sort & Solve/Generar Animaciones de Rata")]
    public static void GenerarAnimacionesDeRata()
    {
        if (!AssetDatabase.IsValidFolder(FramesFolder))
        {
            Debug.LogError($"[RatAnimationBuilder] No se encontró la carpeta de sprites: {FramesFolder}");
            return;
        }

        // 1. Configurar e importar todos los PNG en Assets/Sprits/Rat/160x160/frames/
        int pngConfigurados = ConfigurarSpritesPNG();

        // 2. Asegurar carpeta de salida para animaciones
        AsegurarCarpeta(AnimationsFolder);

        // 3. Generar los 11 AnimationClips (10 fps, propiedad m_Sprite de SpriteRenderer)
        AnimationClip idleSouth = CrearOActualizarClip("Rat_Idle_South", "warrenRat_idle_south", 1, true);
        AnimationClip idleWest = CrearOActualizarClip("Rat_Idle_West", "warrenRat_idle_west", 1, true);
        AnimationClip idleEast = CrearOActualizarClip("Rat_Idle_East", "warrenRat_idle_east", 1, true);
        AnimationClip idleNorth = CrearOActualizarClip("Rat_Idle_North", "warrenRat_idle_north", 1, true);

        AnimationClip walkSouth = CrearOActualizarClip("Rat_Walk_South", "warrenRat_walk_south", 6, true);
        AnimationClip walkWest = CrearOActualizarClip("Rat_Walk_West", "warrenRat_walk_west", 6, true);
        AnimationClip walkEast = CrearOActualizarClip("Rat_Walk_East", "warrenRat_walk_east", 6, true);
        AnimationClip walkNorth = CrearOActualizarClip("Rat_Walk_North", "warrenRat_walk_north", 6, true);

        AnimationClip strikeSouth = CrearOActualizarClip("Rat_Strike_South", "warrenRat_strike_south", 6, false);
        AnimationClip strikeWest = CrearOActualizarClip("Rat_Strike_West", "warrenRat_strike_west", 6, false);
        AnimationClip strikeEast = CrearOActualizarClip("Rat_Strike_East", "warrenRat_strike_east", 6, false);

        // 4. Generar AnimatorController con 3 BlendTrees 2D y transiciones
        CrearAnimatorController(
            idleNorth, idleSouth, idleEast, idleWest,
            walkNorth, walkSouth, walkEast, walkWest,
            strikeSouth, strikeEast, strikeWest
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[RatAnimationBuilder] Generación completada con éxito: " +
            $"{pngConfigurados} PNG configurados, 11 AnimationClips creados y AnimatorController generado en '{ControllerPath}'."
        );
    }

    private static int ConfigurarSpritesPNG()
    {
        string[] archivos = Directory.GetFiles(FramesFolder, "*.png", SearchOption.TopDirectoryOnly);
        int contador = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string archivo in archivos)
            {
                string assetPath = archivo.Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[RatAnimationBuilder] No se pudo obtener TextureImporter para: {assetPath}");
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = CustomPivot;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
                contador++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.Refresh();
        return contador;
    }

    private static AnimationClip CrearOActualizarClip(string nombreClip, string prefijoArchivo, int cantidadFrames, bool loopTime)
    {
        List<ObjectReferenceKeyframe> keyframes = new List<ObjectReferenceKeyframe>(cantidadFrames);

        for (int i = 0; i < cantidadFrames; i++)
        {
            string spritePath = $"{FramesFolder}/{prefijoArchivo}_{i}.png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null)
            {
                Debug.LogWarning($"[RatAnimationBuilder] No se encontró el Sprite esperado: {spritePath}");
                continue;
            }

            keyframes.Add(new ObjectReferenceKeyframe
            {
                time = i / FrameRate,
                value = sprite
            });
        }

        string clipPath = $"{AnimationsFolder}/{nombreClip}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        bool esNuevo = clip == null;

        if (esNuevo)
        {
            clip = new AnimationClip();
        }
        else
        {
            clip.ClearCurves();
        }

        clip.frameRate = FrameRate;

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes.ToArray());

        AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = loopTime;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

        if (esNuevo)
        {
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        else
        {
            EditorUtility.SetDirty(clip);
        }

        return clip;
    }

    private static void CrearAnimatorController(
        AnimationClip idleNorth, AnimationClip idleSouth, AnimationClip idleEast, AnimationClip idleWest,
        AnimationClip walkNorth, AnimationClip walkSouth, AnimationClip walkEast, AnimationClip walkWest,
        AnimationClip strikeSouth, AnimationClip strikeEast, AnimationClip strikeWest)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        // Parámetros
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;

        // BlendTree Idle (Default State)
        BlendTree treeIdle = CrearBlendTree2D(controller, "Idle_BlendTree");
        treeIdle.AddChild(idleNorth, new Vector2(0f, 1f));
        treeIdle.AddChild(idleSouth, new Vector2(0f, -1f));
        treeIdle.AddChild(idleEast, new Vector2(1f, 0f));
        treeIdle.AddChild(idleWest, new Vector2(-1f, 0f));

        AnimatorState estadoIdle = rootStateMachine.AddState("Idle", new Vector3(260f, 120f, 0f));
        estadoIdle.motion = treeIdle;
        rootStateMachine.defaultState = estadoIdle;

        // BlendTree Walk
        BlendTree treeWalk = CrearBlendTree2D(controller, "Walk_BlendTree");
        treeWalk.AddChild(walkNorth, new Vector2(0f, 1f));
        treeWalk.AddChild(walkSouth, new Vector2(0f, -1f));
        treeWalk.AddChild(walkEast, new Vector2(1f, 0f));
        treeWalk.AddChild(walkWest, new Vector2(-1f, 0f));

        AnimatorState estadoWalk = rootStateMachine.AddState("Walk", new Vector3(540f, 120f, 0f));
        estadoWalk.motion = treeWalk;

        // BlendTree Strike (usa Rat_Strike_East como respaldo para arriba (0, 1))
        BlendTree treeStrike = CrearBlendTree2D(controller, "Strike_BlendTree");
        treeStrike.AddChild(strikeSouth, new Vector2(0f, -1f));
        treeStrike.AddChild(strikeEast, new Vector2(1f, 0f));
        treeStrike.AddChild(strikeWest, new Vector2(-1f, 0f));
        treeStrike.AddChild(strikeEast, new Vector2(0f, 1f));

        AnimatorState estadoStrike = rootStateMachine.AddState("Strike", new Vector3(400f, -20f, 0f));
        estadoStrike.motion = treeStrike;

        // Transición: Idle -> Walk (Speed > 0.01, hasExitTime = false, duration = 0)
        AnimatorStateTransition idleToWalk = estadoIdle.AddTransition(estadoWalk);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0f;
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.01f, "Speed");

        // Transición: Walk -> Idle (Speed < 0.01, hasExitTime = false, duration = 0)
        AnimatorStateTransition walkToIdle = estadoWalk.AddTransition(estadoIdle);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0f;
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.01f, "Speed");

        // Transición: Any State -> Strike (Attack, hasExitTime = false, duration = 0, canTransitionToSelf = false)
        AnimatorStateTransition anyToStrike = rootStateMachine.AddAnyStateTransition(estadoStrike);
        anyToStrike.hasExitTime = false;
        anyToStrike.duration = 0f;
        anyToStrike.canTransitionToSelf = false;
        anyToStrike.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        // Transición: Strike -> Walk (hasExitTime = true, exitTime = 1f, duration = 0, sin condiciones)
        AnimatorStateTransition strikeToWalk = estadoStrike.AddTransition(estadoWalk);
        strikeToWalk.hasExitTime = true;
        strikeToWalk.exitTime = 1f;
        strikeToWalk.duration = 0f;

        EditorUtility.SetDirty(controller);
    }

    private static BlendTree CrearBlendTree2D(AnimatorController controller, string nombre)
    {
        BlendTree tree = new BlendTree
        {
            name = nombre,
            blendType = BlendTreeType.SimpleDirectional2D,
            blendParameter = "MoveX",
            blendParameterY = "MoveY",
            useAutomaticThresholds = false
        };

        AssetDatabase.AddObjectToAsset(tree, controller);
        return tree;
    }

    private static void AsegurarCarpeta(string rutaCarpeta)
    {
        if (AssetDatabase.IsValidFolder(rutaCarpeta)) return;

        string[] partes = rutaCarpeta.Split('/');
        string rutaActual = partes[0];

        for (int i = 1; i < partes.Length; i++)
        {
            string siguienteRuta = $"{rutaActual}/{partes[i]}";
            if (!AssetDatabase.IsValidFolder(siguienteRuta))
            {
                AssetDatabase.CreateFolder(rutaActual, partes[i]);
            }
            rutaActual = siguienteRuta;
        }
    }
}
