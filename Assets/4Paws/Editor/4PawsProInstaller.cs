#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Paws4.Editor
{
    public class Paws4ProInstaller : EditorWindow
    {
        private const string Paws4Parameter = "4Paws";
        private const string LocomotionLayer = "4Paws_locomotion";
        private const string AfkLayer = "4Paws_AFK";

        private const string TemplateFolder = "Assets/4Paws/Templates(do not modify)";
        private const string BaseLayerTemplatePath = TemplateFolder + "/4Paws_base_layer.controller";
        private const string FullBaseTemplatePath = TemplateFolder + "/4Paws_full_base_controller.controller";
        private const string ActionLayerTemplatePath = TemplateFolder + "/4Paws_action_layer.controller";
        private const string DefaultTogglePrefabPath = TemplateFolder + "/4Paws_toogle_default.prefab";
        private const string AutoCameraTogglePrefabPath = TemplateFolder + "/4Paws_toogle_autocam.prefab";
        private const string DefaultGoTogglePrefabPath = TemplateFolder + "/4Paws_toogle_default_go.prefab";
        private const string AutoCameraGoTogglePrefabPath = TemplateFolder + "/4Paws_toogle_autocam_go.prefab";
        private const string ManualCameraTogglePrefabPath = TemplateFolder + "/4Paws_mancamera_toggle.prefab";
        private const string SitTogglePrefabPath = TemplateFolder + "/4Paws_sit_toggle.prefab";
        private const string TailTogglePrefabPath = TemplateFolder + "/4Paws_tail_chasing_toggle.prefab";
        private const string AutoTogglePrefabPath = TemplateFolder + "/4Paws_auto_toggle.prefab";
        private const string AutoParameter = "4Paws/Auto";
        private const string GoGoAutoParameter = "Go/4Paws/Auto";
        private const string AutoWaitStatePrefix = "4Paws Auto biped wait";
        private const string VelocityMagnitudeParameter = "VelocityMagnitude";
        private const float AutoEnterSpeed = 3f;
        private const float AutoExitSpeed = 2.5f;
        private const float AutoDelaySeconds = 0.5f;
        private const string SitAfkClipPath = "Assets/4Paws/Animation/a_4Paws_Sit_Idle.anim";
        private const string TailAfkClipPath = "Assets/4Paws/Animation/a_4Paws_CatchUpTail.anim";
        public const string Version = "1.04";
        private const string GumroadUrl = "https://himasters.gumroad.com";
        private const string TiktokUrl = "https://www.tiktok.com/@himasters_vrc";
        private const string DiscordUrl = "https://discord.gg/XVHqjsVc7E";
        private const float CameraHeightFromViewY = 0.35f;
        private const float CameraForwardFromViewY = 0.50f;
        private const float PatchedSceneOffsetZ = 2f;
        private static readonly Vector3 FallbackCameraPosition = new Vector3(0f, 0.85f, 0.85f);

        private const int BaseLayerType = 0;
        private const int ActionLayerType = 4;

        [SerializeField] private GameObject avatar;
        [SerializeField] private Component vrcFuryFullController;
        [SerializeField] private AnimatorController baseController;
        [SerializeField] private AnimatorController actionController;
        [SerializeField] private PatchType patchType = PatchType.CustomLocomotion;
        [SerializeField] private Platform platform = Platform.Desktop;
        [SerializeField] private CameraMode cameraMode = CameraMode.Manual;
        [SerializeField] private bool installAfk = true;
        [SerializeField] private AfkAnimation afkAnimation = AfkAnimation.TailChasing;
        [SerializeField] private bool installSitToggle = true;
        [SerializeField] private bool installTailChasingToggle = true;
        [SerializeField] private bool installAutoMode = true;
        [SerializeField] private FixWriteDefaultsOption fixWriteDefaults = FixWriteDefaultsOption.Disabled;
        [SerializeField] private string outputFolder = "Assets/4Paws/Your Avatar Patched";

        private Vector2 scroll;
        private string lastDetectMessage;

        private enum Platform
        {
            Desktop,
            Android
        }

        private enum CameraMode
        {
            Manual,
            Auto,
            None
        }

        private enum PatchType
        {
            CustomLocomotion,
            GoGoLoco
        }

        private enum AfkAnimation
        {
            TailChasing,
            Sit
        }

        private enum FixWriteDefaultsOption
        {
            Disabled,
            Auto,
            ForceOn,
            ForceOff
        }

        [MenuItem("Tools/4Paws Pro Installer")]
        private static void Open()
        {
            GetWindow<Paws4ProInstaller>("4Paws Pro Installer " + Version);
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("4Paws Pro Installer v" + Version, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "This installer creates a patched copy of your avatar. It does not edit the original avatar, GoGo Loco, or custom locomotion assets.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            DrawAvatarSection();
            EditorGUILayout.Space(10);
            DrawPlatformSection();
            EditorGUILayout.Space(10);
            DrawControllerSection();
            EditorGUILayout.Space(10);
            DrawPatchTypeSection();
            EditorGUILayout.Space(10);
            DrawOptionsSection();
            EditorGUILayout.Space(10);

            using (new EditorGUI.DisabledScope(avatar == null))
            {
                var installButton = IsPatched4PawsAvatar(avatar) ? "Modify 4Paws Patch" : "Install 4Paws Patch";
                if (GUILayout.Button(installButton, GUILayout.Height(36)))
                {
                    RunWithDialog(InstallPatch);
                }
            }

            EditorGUILayout.Space(8);
            DrawLinksAndSupport();

            EditorGUILayout.EndScrollView();
        }

        private static void DrawLinksAndSupport()
        {
            EditorGUILayout.LabelField("Links & Support", EditorStyles.boldLabel);
            DrawSupportLink("Discord", "Support, feedback & community.", DiscordUrl);
            DrawSupportLink("TikTok", "Latest updates & video showcases.", TiktokUrl);
            DrawSupportLink("Gumroad", "Free & paid avatar assets.", GumroadUrl);
        }

        private static void DrawSupportLink(string label, string description, string url)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(label, GUILayout.Width(90)))
            {
                Application.OpenURL(url);
            }
            EditorGUILayout.LabelField(description, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawAvatarSection()
        {
            EditorGUILayout.LabelField("Avatar", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            avatar = (GameObject)EditorGUILayout.ObjectField("Avatar", avatar, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
            {
                ClearDetectedControllers();
                if (avatar != null && HasAvatarDescriptor(avatar))
                {
                    RunWithDialog(() => AutoDetectControllers(false));
                }
                else
                {
                    lastDetectMessage = null;
                }
            }

            if (GUILayout.Button("Use Selected Avatar"))
            {
                UseSelectedAvatar();
            }

            if (avatar == null)
            {
                EditorGUILayout.HelpBox("Select an avatar in the scene or drag an avatar prefab here.", MessageType.Warning);
            }
            else if (!HasAvatarDescriptor(avatar))
            {
                EditorGUILayout.HelpBox("The selected object does not look like a VRChat avatar. Select the root object with VRCAvatarDescriptor.", MessageType.Warning);
            }
        }

        private void DrawControllerSection()
        {
            EditorGUILayout.LabelField("Detected / Manual Controllers", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("VRCFury Full Controller", vrcFuryFullController, typeof(Component), true);
            }

            baseController = (AnimatorController)EditorGUILayout.ObjectField(
                "Base Controller", baseController, typeof(AnimatorController), false);
            actionController = (AnimatorController)EditorGUILayout.ObjectField(
                "Action Controller", actionController, typeof(AnimatorController), false);

            if (!string.IsNullOrEmpty(lastDetectMessage))
            {
                EditorGUILayout.HelpBox(lastDetectMessage, MessageType.Info);
            }

            if (baseController == null)
            {
                EditorGUILayout.HelpBox(
                    "No Base controller is selected. The installer will use the full 4Paws base template. For GoGo Loco or custom locomotion, Auto Detect should normally find a Base controller.",
                    MessageType.Info);
            }
        }

        private void DrawPlatformSection()
        {
            EditorGUILayout.LabelField("Target Platform", EditorStyles.boldLabel);
            platform = (Platform)GUILayout.Toolbar(
                (int)platform,
                new[] { "Desktop (PC / SteamVR)", "Android (Quest / Pico)" });

            EditorGUILayout.LabelField(
                platform == Platform.Desktop
                    ? "Desktop can install the optional 4Paws camera toggle."
                    : "Android / Quest does not support the 4Paws camera. Camera features will be skipped.",
                EditorStyles.miniLabel);

            if (platform == Platform.Android)
            {
                cameraMode = CameraMode.None;
            }
            else if (cameraMode == CameraMode.None)
            {
                cameraMode = CameraMode.Manual;
            }

            if (platform == Platform.Desktop)
            {
                var cameraIndex = GUILayout.Toolbar(
                    cameraMode == CameraMode.Auto ? 1 : 0,
                    new[] { "Manual Camera", "Auto Camera" });
                cameraMode = cameraIndex == 1
                    ? CameraMode.Auto
                    : CameraMode.Manual;
            }
            else
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.EnumPopup("Camera", cameraMode);
                }
            }
        }

        private void DrawPatchTypeSection()
        {
            EditorGUILayout.LabelField("Patch Type", EditorStyles.boldLabel);
            patchType = (PatchType)EditorGUILayout.EnumPopup("VRCFury Toggle Template", patchType);
            EditorGUILayout.HelpBox(
                patchType == PatchType.GoGoLoco
                    ? "GoGo Loco mode copies the ready-made _go VRCFury toggle prefab. The installer does not create or rename GoGo parameters."
                    : "Custom mode copies the standard 4Paws VRCFury toggle prefab.",
                MessageType.Info);
        }

        private void DrawOptionsSection()
        {
            EditorGUILayout.LabelField("Patch Options", EditorStyles.boldLabel);
            installAfk = EditorGUILayout.ToggleLeft("Install AFK layer", installAfk);
            if (installAfk)
            {
                afkAnimation = (AfkAnimation)EditorGUILayout.EnumPopup("AFK Animation", afkAnimation);
            }
            installSitToggle = EditorGUILayout.ToggleLeft("Install Sit toggle", installSitToggle);
            installTailChasingToggle = EditorGUILayout.ToggleLeft("Install Tail Chasing toggle", installTailChasingToggle);
            installAutoMode = EditorGUILayout.ToggleLeft("Install Auto mode toggle (four legs while running)", installAutoMode);
            if (installAutoMode)
            {
                EditorGUILayout.HelpBox(
                    "Adds the menu toggle 4Paws/Auto (saved, default off). With Auto on, running faster than 3 m/s for 0.5 s switches to four legs; "
                    + "slowing below 2.5 m/s stands up again. The 4paws mode toggle still forces four legs.",
                    MessageType.None);
            }
            fixWriteDefaults = (FixWriteDefaultsOption)EditorGUILayout.EnumPopup("Fix Write Defaults", fixWriteDefaults);
            EditorGUILayout.HelpBox(
                "Default: Disabled. Use ForceOn only for avatars that need VRCFury Fix Write Defaults on the avatar root, such as Drazerk-style WD conflicts.",
                MessageType.None);
            outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);
        }

        private static void RunWithDialog(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("4Paws installer", e.Message, "OK");
            }
        }

        private void UseSelectedAvatar()
        {
            var selected = Selection.activeGameObject ?? Selection.activeObject as GameObject;
            var root = ResolveAvatarRoot(selected);
            if (root == null)
            {
                EditorUtility.DisplayDialog(
                    "4Paws installer",
                    "Select the avatar root or any object inside the avatar hierarchy.",
                    "OK");
                return;
            }

            avatar = root;
            AutoDetectControllers(false);
        }

        private void AutoDetectControllers(bool preserveManualControllers)
        {
            if (avatar == null)
            {
                UseSelectedAvatar();
            }

            if (avatar == null || !HasAvatarDescriptor(avatar))
            {
                throw new InvalidOperationException("Select or drag a valid VRChat avatar first.");
            }

            var manualFullController = preserveManualControllers ? vrcFuryFullController : null;
            var manualBaseController = preserveManualControllers ? baseController : null;
            var manualActionController = preserveManualControllers ? actionController : null;

            var detectedFullController = FindBestFullController(avatar, out var detectedBase, out var detectedAction);
            vrcFuryFullController = manualFullController != null ? manualFullController : detectedFullController;
            baseController = manualBaseController != null ? manualBaseController : detectedBase;
            actionController = manualActionController != null ? manualActionController : detectedAction;

            if (baseController == null || actionController == null)
            {
                var descriptor = FindAvatarDescriptor(avatar);
                if (descriptor != null)
                {
                    if (baseController == null)
                    {
                        baseController = GetDescriptorController(descriptor, "Base");
                    }
                    if (actionController == null)
                    {
                        actionController = GetDescriptorController(descriptor, "Action");
                    }
                }
            }

            AutoSelectPatchTypeFromCurrentSelection();

            var parts = new List<string>();
            parts.Add(vrcFuryFullController != null
                ? "Found VRCFury Full Controller with Base layer."
                : "No VRCFury Full Controller with Base layer found. The installer will create one.");
            parts.Add(baseController != null
                ? "Base: " + baseController.name
                : "Base: not found.");
            parts.Add(actionController != null
                ? "Action: " + actionController.name
                : "Action: not found.");
            parts.Add("Patch type: " + (patchType == PatchType.GoGoLoco ? "GoGo Loco (_go prefab)" : "Custom locomotion"));
            if (preserveManualControllers)
            {
                parts.Add("Manual controller fields were preserved.");
            }
            lastDetectMessage = string.Join("\n", parts);
        }

        private void ClearDetectedControllers()
        {
            vrcFuryFullController = null;
            baseController = null;
            actionController = null;
        }

        private void AutoSelectPatchTypeFromCurrentSelection()
        {
            patchType = IsGoGoLocoSelection()
                ? PatchType.GoGoLoco
                : PatchType.CustomLocomotion;
        }

        private bool IsGoGoLocoSelection()
        {
            return LooksLikeGoGoLoco(baseController)
                   || LooksLikeGoGoLoco(actionController)
                   || LooksLikeGoGoLoco(vrcFuryFullController);
        }

        private static bool LooksLikeGoGoLoco(UnityEngine.Object value)
        {
            if (value == null) return false;
            if (ContainsGoGoName(value.name)) return true;

            var path = AssetDatabase.GetAssetPath(value);
            return ContainsGoGoName(path);
        }

        private static bool LooksLikeGoGoLoco(Component component)
        {
            if (component == null) return false;
            return ContainsGoGoName(component.name)
                   || ContainsGoGoName(component.gameObject != null ? component.gameObject.name : null)
                   || ContainsGoGoName(AssetDatabase.GetAssetPath(component));
        }

        private static bool ContainsGoGoName(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            return value.IndexOf("gogo", StringComparison.OrdinalIgnoreCase) >= 0
                   || value.IndexOf("goloco", StringComparison.OrdinalIgnoreCase) >= 0
                   || value.IndexOf("go loco", StringComparison.OrdinalIgnoreCase) >= 0
                   || value.IndexOf("go_loco", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void InstallPatch()
        {
            var inputAvatar = avatar;
            var rawInputWasSceneObject = IsSceneObject(inputAvatar);
            var rawInputIsPatched = IsPatched4PawsAvatar(inputAvatar);
            var rawInputSceneTransform = rawInputIsPatched && rawInputWasSceneObject
                ? CaptureSceneTransform(inputAvatar)
                : null;
            var inputAvatarRoot = ResolveAvatarRoot(inputAvatar);
            var inputWasSceneObject = IsSceneObject(inputAvatarRoot);
            var inputIsPatched = rawInputIsPatched || IsPatched4PawsAvatar(inputAvatarRoot);
            var inputSceneTransform = rawInputSceneTransform ?? (inputIsPatched && inputWasSceneObject
                ? CaptureSceneTransform(inputAvatarRoot)
                : null);

            avatar = inputAvatarRoot;
            if (avatar == null)
            {
                throw new InvalidOperationException("Select or drag a valid VRChat avatar first.");
            }

            ValidateTemplates();
            EnsureAssetFolder(outputFolder);

            var selectedAvatar = inputIsPatched ? inputAvatarRoot : avatar;
            var selectedWasSceneObject = inputIsPatched ? inputWasSceneObject : IsSceneObject(selectedAvatar);
            var updateExistingPatch = inputIsPatched;
            var updateSceneTransform = inputSceneTransform;
            if (updateExistingPatch && string.IsNullOrEmpty(FindBackupPathForPatchedAvatar(selectedAvatar)))
            {
                throw new InvalidOperationException(
                    "This is a 4Paws patched avatar, but its original backup was not found in:\n"
                    + outputFolder
                    + "\n\nModify requires the matching Backup_*_before_4Paws.prefab file. Select the original unpatched avatar for a new install, or restore the backup before modifying this patched avatar.");
            }
            var installSource = ResolveInstallSource(selectedAvatar, updateExistingPatch, out var backupPath, out var installName);

            var previousAvatar = avatar;
            avatar = installSource;
            try
            {
                AutoDetectControllers(!updateExistingPatch);
                AutoSelectPatchTypeFromCurrentSelection();
            }
            finally
            {
                avatar = previousAvatar;
            }

            var baseLayerTemplate = LoadRequired<AnimatorController>(BaseLayerTemplatePath);

            AnimatorController generatedBase = null;
            AnimatorController generatedAction = null;

                if (baseController != null)
                {
                    generatedBase = CopyController(baseController, "4Paws_" + SanitizeFileName(installName) + "_Base.controller");
                    AddLayerAndParameters(generatedBase, baseLayerTemplate, LocomotionLayer);
                    if (installAutoMode) ApplyAutoMode(generatedBase, LocomotionLayer);
                    EnsureVrcLocomotionParameters(generatedBase);
                    RemoveBrokenTransitions(generatedBase);
                    GuardTrackingRestoreTransitions(generatedBase);
                    GuardOriginalJumpFallTransitions(generatedBase);
                }
                else
            {
                lastDetectMessage = AppendLine(
                    lastDetectMessage,
                    "Simple install mode: no existing locomotion was found, so 4Paws will provide the Base layer.");
                    generatedBase = CopyController(
                        LoadRequired<AnimatorController>(FullBaseTemplatePath),
                        "4Paws_" + SanitizeFileName(installName) + "_Base.controller");
                    EnsureVrcLocomotionParameters(generatedBase);
                    ForceLayerWeight(generatedBase, 1f);
                    if (installAutoMode) ApplyAutoMode(generatedBase, null);
                    RemoveBrokenTransitions(generatedBase);
                    GuardTrackingRestoreTransitions(generatedBase);
                    GuardOriginalJumpFallTransitions(generatedBase);
                }

            if (installAfk)
            {
                if (actionController != null)
                {
                    generatedAction = CopyController(actionController, "4Paws_" + SanitizeFileName(installName) + "_Action.controller");
                    AddLayerAndParameters(generatedAction, LoadRequired<AnimatorController>(ActionLayerTemplatePath), AfkLayer);
                    ConfigureAfkLayer(generatedAction);
                    RemoveBrokenTransitions(generatedAction);
                }
                else
                {
                    generatedAction = CopyController(
                        LoadRequired<AnimatorController>(ActionLayerTemplatePath),
                        "4Paws_" + SanitizeFileName(installName) + "_Action.controller");
                    ForceLayerWeight(generatedAction, 1f);
                    ConfigureAfkLayer(generatedAction);
                    RemoveBrokenTransitions(generatedAction);
                }
            }

            AssetDatabase.SaveAssets();

            var existingPatchedPrefabPath = updateExistingPatch ? GetExistingPatchedPrefabPath(selectedAvatar) : string.Empty;
            if (updateExistingPatch && string.IsNullOrEmpty(existingPatchedPrefabPath))
            {
                throw new InvalidOperationException(
                    "Update needs an existing patched prefab asset to overwrite, but the selected avatar is not linked to a prefab asset.\n\n"
                    + "Select the 4Paws patched prefab asset or a scene instance of that prefab.");
            }

            var prefabPath = !string.IsNullOrEmpty(existingPatchedPrefabPath)
                ? existingPatchedPrefabPath
                : AssetDatabase.GenerateUniqueAssetPath(
                    outputFolder.TrimEnd('/', '\\').Replace('\\', '/') + "/4Paws_" + SanitizeFileName(installName) + ".prefab");

            GameObject workingRoot = null;
            var loadedPrefabContents = false;
            try
            {
                workingRoot = CreateWorkingAvatar(installSource, out loadedPrefabContents);
                workingRoot.name = "4Paws_" + installName;

                var fullController = FindBestFullController(workingRoot, out _, out _);
                if (fullController == null)
                {
                    fullController = CreateFullControllerFromTemplate(workingRoot);
                }
                else
                {
                    MakePrefabInstanceEditable(fullController.gameObject);
                    fullController = FindBestFullController(workingRoot, out _, out _) ?? fullController;
                    AddModeToggleToExistingFullController(fullController.gameObject);
                }

                EnsureFullControllerGlobalParam(fullController, Paws4Parameter);
                SetFullControllerEntry(fullController, generatedBase, BaseLayerType);
                if (generatedAction != null)
                {
                    SetFullControllerEntry(fullController, generatedAction, ActionLayerType);
                }

                var descriptor = FindAvatarDescriptor(workingRoot);
                if (descriptor != null)
                {
                    ClearDescriptorController(descriptor, "Base");
                    if (generatedAction != null)
                    {
                        ClearDescriptorController(descriptor, "Action");
                    }
                }

                if (installSitToggle && ShouldCopyOptionalAnimationTogglesToFullController(fullController))
                {
                    CopyToggleComponentsFromPrefab(SitTogglePrefabPath, fullController.gameObject);
                }
                if (installTailChasingToggle && ShouldCopyOptionalAnimationTogglesToFullController(fullController))
                {
                    CopyToggleComponentsFromPrefab(TailTogglePrefabPath, fullController.gameObject);
                }
                if (installAutoMode)
                {
                    var autoToggles = CopyToggleComponentsFromPrefab(AutoTogglePrefabPath, fullController.gameObject);
                    EnsureFullControllerGlobalParam(fullController, AutoParameter);
                    if (patchType == PatchType.GoGoLoco)
                    {
                        // GoGo Loco's Full Controller rewrites the Base parameters to Go/* (4Paws -> Go/4Paws),
                        // exactly why the _go mode toggle drives Go/4Paws. Auto needs the same link.
                        foreach (var toggle in autoToggles)
                        {
                            var content = GetVrcFuryContent(toggle);
                            SetMemberValue(content, "enableDriveGlobalParam", true);
                            SetMemberValue(content, "driveGlobalParam", GoGoAutoParameter);
                            EditorUtility.SetDirty(toggle);
                        }
                    }
                }

                NormalizePaws4Strings(workingRoot);
                EnsureFullControllerGlobalParam(fullController, Paws4Parameter);
                ApplyFixWriteDefaults(workingRoot);

                if (PrefabUtility.SaveAsPrefabAsset(workingRoot, prefabPath) == null)
                {
                    throw new InvalidOperationException("Unity failed to save the patched avatar prefab.");
                }
                VerifySavedPrefabReferences(prefabPath, generatedBase, generatedAction);
            }
            finally
            {
                if (workingRoot != null)
                {
                    if (loadedPrefabContents) PrefabUtility.UnloadPrefabContents(workingRoot);
                    else DestroyImmediate(workingRoot);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var patchedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (updateExistingPatch && updateSceneTransform != null)
            {
                PreserveUpdatedPrefabRootTransform(prefabPath, updateSceneTransform);
                patchedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            GameObject sceneInstance = null;
            if (!updateExistingPatch)
            {
                sceneInstance = AddPatchedAvatarToScene(patchedPrefab, selectedAvatar);
            }
            else if (selectedWasSceneObject)
            {
                sceneInstance = ReplaceUpdatedSceneInstance(selectedAvatar, patchedPrefab, updateSceneTransform);
            }
            Selection.activeObject = updateExistingPatch && selectedWasSceneObject
                ? (sceneInstance != null ? sceneInstance : selectedAvatar)
                : (sceneInstance != null ? sceneInstance : patchedPrefab);
            EditorGUIUtility.PingObject(Selection.activeObject);
            var actionLabel = updateExistingPatch ? "Updated patched avatar" : "Created patched avatar";
            var sceneMessage = updateExistingPatch
                ? "\n\nUpdated the existing patched prefab asset. No duplicate avatar was added to the scene."
                : "\n\nAdded the patched avatar to the scene at original position +2m on Z.";
                if (!SessionState.GetBool("4Paws.SuppressSuccessDialogs", false))
                {
                    EditorUtility.DisplayDialog(
                        "4Paws installer",
                        actionLabel + ":\n" + prefabPath
                        + "\n\nOriginal backup:\n" + backupPath
                        + sceneMessage
                        + "\n\nThe original avatar and controllers were not modified.",
                        "OK");
                }
        }

        // 1.04 Auto mode (accepted in 4P-006): the same graph change as Pro/Auto/4Paws_Auto_VRCFury.prefab,
        // applied to the generated Base copy. Every transition gated by the manual 4Paws Bool gets an Auto twin:
        // entry = Auto on and VelocityMagnitude > 3 for 0.5 s (a wait state that plays the source state's own
        // motion), exit = manual off and (Auto off or VelocityMagnitude < 2.5). Manual 4Paws always wins.
        // No FX layer, timer clip or runtime component is added.
        private static void ApplyAutoMode(AnimatorController controller, string layerName)
        {
            if (controller == null) return;
            EnsureParameter(controller, AutoParameter, AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, VelocityMagnitudeParameter, AnimatorControllerParameterType.Float);

            var entries = 0;
            var exits = 0;
            foreach (var layer in controller.layers)
            {
                if (layer.stateMachine == null) continue;
                if (layerName != null && !string.Equals(layer.name, layerName, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var machine in EnumerateStateMachines(layer.stateMachine))
                {
                    foreach (var child in machine.states.ToArray())
                    {
                        var state = child.state;
                        if (state == null || state.name.StartsWith(AutoWaitStatePrefix, StringComparison.Ordinal)) continue;
                        foreach (var transition in state.transitions.ToArray())
                        {
                            if (transition == null || transition.destinationState == null) continue;
                            if (transition.conditions.Any(c => c.parameter == AutoParameter)) continue;
                            var manual = transition.conditions.Where(c => c.parameter == Paws4Parameter).ToArray();
                            if (manual.Length != 1) continue;

                            var others = transition.conditions.Where(c => c.parameter != Paws4Parameter).ToArray();
                            if (manual[0].mode == AnimatorConditionMode.If)
                            {
                                AddAutoEntry(controller, machine, state, transition, others);
                                entries++;
                            }
                            else if (manual[0].mode == AnimatorConditionMode.IfNot)
                            {
                                var speedExit = state.AddTransition(transition.destinationState);
                                CopyTransitionSettings(transition, speedExit);
                                speedExit.name = "4Paws Auto exit: manual off and speed below 2.5";
                                foreach (var condition in transition.conditions) speedExit.AddCondition(condition.mode, condition.threshold, condition.parameter);
                                speedExit.AddCondition(AnimatorConditionMode.Less, AutoExitSpeed, VelocityMagnitudeParameter);

                                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, AutoParameter);
                                if (string.IsNullOrEmpty(transition.name)) transition.name = "Exit: manual off and Auto off";
                                EditorUtility.SetDirty(transition);
                                exits++;
                            }
                        }
                        EditorUtility.SetDirty(state);
                    }
                }
            }

            if (entries == 0 || exits == 0)
            {
                throw new InvalidOperationException(
                    "Auto mode could not find the 4Paws entry/exit transitions in " + controller.name
                    + " (entries " + entries + ", exits " + exits + "). Disable Auto mode or report this avatar to support.");
            }

            Debug.Log("4Paws installer added Auto mode to " + controller.name + ": " + entries + " entry, " + exits + " exit transition(s).");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static void AddAutoEntry(
            AnimatorController controller,
            AnimatorStateMachine machine,
            AnimatorState source,
            AnimatorStateTransition manualEntry,
            AnimatorCondition[] otherConditions)
        {
            var quad = manualEntry.destinationState;
            var waitName = AutoWaitStatePrefix;
            for (var i = 2; machine.states.Any(s => s.state != null && s.state.name == waitName); i++)
            {
                waitName = AutoWaitStatePrefix + " " + i;
            }

            var sourcePosition = machine.states.First(s => s.state == source).position;
            var wait = machine.AddState(waitName, sourcePosition + new Vector3(0f, 80f, 0f));
            wait.motion = source.motion;
            wait.speed = source.speed;
            wait.speedParameter = source.speedParameter;
            wait.speedParameterActive = source.speedParameterActive;
            wait.mirror = source.mirror;
            wait.writeDefaultValues = source.writeDefaultValues;
            wait.iKOnFeet = source.iKOnFeet;
            CopyStateBehaviours(source, wait);

            // The wait plays the source's own motion; a fixed 0.5 s blend from the source into it is the clock.
            var entry = source.AddTransition(wait);
            CopyTransitionSettings(manualEntry, entry);
            entry.name = "4Paws Auto starts biped wait";
            entry.hasExitTime = false;
            entry.hasFixedDuration = true;
            entry.duration = AutoDelaySeconds;
            entry.offset = 0f;
            entry.interruptionSource = TransitionInterruptionSource.Source;
            entry.AddCondition(AnimatorConditionMode.If, 0f, AutoParameter);
            entry.AddCondition(AnimatorConditionMode.Greater, AutoEnterSpeed, VelocityMagnitudeParameter);
            foreach (var condition in otherConditions) entry.AddCondition(condition.mode, condition.threshold, condition.parameter);

            AnimatorStateTransition Add(AnimatorState destination, string name)
            {
                var t = wait.AddTransition(destination);
                t.name = name;
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = 0f;
                t.offset = 0f;
                return t;
            }

            var manualBypass = Add(quad, "4Paws Auto: manual bypasses delay");
            manualBypass.AddCondition(AnimatorConditionMode.If, 0f, Paws4Parameter);
            var autoOff = Add(source, "4Paws Auto: cancel wait, Auto off");
            autoOff.AddCondition(AnimatorConditionMode.IfNot, 0f, AutoParameter);
            autoOff.AddCondition(AnimatorConditionMode.IfNot, 0f, Paws4Parameter);
            var slow = Add(source, "4Paws Auto: cancel wait, no longer running");
            slow.AddCondition(AnimatorConditionMode.Less, AutoEnterSpeed + 0.0001f, VelocityMagnitudeParameter);
            slow.AddCondition(AnimatorConditionMode.IfNot, 0f, Paws4Parameter);
            var ready = Add(quad, "4Paws Auto: four legs after 0.5 seconds");
            ready.AddCondition(AnimatorConditionMode.If, 0f, AutoParameter);
            ready.AddCondition(AnimatorConditionMode.Greater, AutoEnterSpeed, VelocityMagnitudeParameter);
            foreach (var condition in otherConditions) ready.AddCondition(condition.mode, condition.threshold, condition.parameter);

            EditorUtility.SetDirty(wait);
            EditorUtility.SetDirty(source);
            EditorUtility.SetDirty(controller);
        }

        private static void CopyTransitionSettings(AnimatorStateTransition source, AnimatorStateTransition target)
        {
            target.hasExitTime = source.hasExitTime;
            target.exitTime = source.exitTime;
            target.hasFixedDuration = source.hasFixedDuration;
            target.duration = source.duration;
            target.offset = source.offset;
            target.interruptionSource = source.interruptionSource;
            target.orderedInterruption = source.orderedInterruption;
            target.canTransitionToSelf = source.canTransitionToSelf;
            target.mute = source.mute;
            target.solo = source.solo;
        }

        private static IEnumerable<AnimatorStateMachine> EnumerateStateMachines(AnimatorStateMachine machine)
        {
            if (machine == null) yield break;
            yield return machine;
            foreach (var child in machine.stateMachines)
            {
                foreach (var nested in EnumerateStateMachines(child.stateMachine))
                {
                    yield return nested;
                }
            }
        }

        private void ValidateTemplates()
        {
            LoadRequired<AnimatorController>(BaseLayerTemplatePath);
            LoadRequired<AnimatorController>(FullBaseTemplatePath);
            LoadRequired<AnimatorController>(ActionLayerTemplatePath);
            LoadRequired<GameObject>(GetModeToggleTemplatePath());
            LoadRequired<AnimationClip>(GetAfkClipPath());
            if (platform == Platform.Desktop && cameraMode == CameraMode.Manual)
            {
                LoadRequired<GameObject>(ManualCameraTogglePrefabPath);
            }
            if (installSitToggle) LoadRequired<GameObject>(SitTogglePrefabPath);
            if (installTailChasingToggle) LoadRequired<GameObject>(TailTogglePrefabPath);
            if (installAutoMode) LoadRequired<GameObject>(AutoTogglePrefabPath);
        }

        private string GetModeToggleTemplatePath()
        {
            if (patchType == PatchType.GoGoLoco)
            {
                return platform == Platform.Desktop && cameraMode == CameraMode.Auto
                    ? AutoCameraGoTogglePrefabPath
                    : DefaultGoTogglePrefabPath;
            }

            if (platform == Platform.Desktop && cameraMode == CameraMode.Auto)
            {
                return AutoCameraTogglePrefabPath;
            }

            if (platform == Platform.Desktop && cameraMode == CameraMode.Manual)
            {
                return DefaultTogglePrefabPath;
            }

            return DefaultTogglePrefabPath;
        }

        private string GetAfkClipPath()
        {
            return afkAnimation == AfkAnimation.Sit ? SitAfkClipPath : TailAfkClipPath;
        }

        private bool ModeTemplateIncludesOptionalToggles()
        {
            return false;
        }

        private bool ShouldCopyOptionalAnimationTogglesToFullController(Component fullController)
        {
            if (ModeTemplateIncludesOptionalToggles())
            {
                return false;
            }

            return true;
        }

        private AnimatorController CopyController(AnimatorController source, string fileName)
        {
            if (source == null) throw new InvalidOperationException("A controller is missing.");
            var sourcePath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(sourcePath))
            {
                throw new InvalidOperationException("Controller must be an asset: " + source.name);
            }

            var targetPath = AssetDatabase.GenerateUniqueAssetPath(outputFolder.TrimEnd('/', '\\').Replace('\\', '/') + "/" + fileName);
            if (!AssetDatabase.CopyAsset(sourcePath, targetPath))
            {
                throw new InvalidOperationException("Failed to copy controller: " + sourcePath);
            }
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(targetPath);
        }

        private static void AddLayerAndParameters(
            AnimatorController target, AnimatorController template, string layerName)
        {
            if (target == null || template == null)
            {
                throw new InvalidOperationException("A required controller template is missing.");
            }

            foreach (var parameter in template.parameters)
            {
                if (IsVrcBuiltInLocomotionParameter(parameter.name)) continue;

                var existing = target.parameters.FirstOrDefault(item => item.name == parameter.name);
                if (existing != null)
                {
                    if (existing.type != parameter.type)
                    {
                        throw new InvalidOperationException(
                            "Parameter conflict in " + target.name + ": " + parameter.name
                            + " already exists as " + existing.type + ", but 4Paws requires " + parameter.type + ".");
                    }
                    continue;
                }
                target.AddParameter(CloneParameter(parameter));
            }

            if (target.layers.Any(layer => layer.name == layerName))
            {
                ForceLayerWeight(target, 1f, layerName);
                EditorUtility.SetDirty(target);
                return;
            }

            var sourceLayer = template.layers.FirstOrDefault(layer => layer.name == layerName);
            if (sourceLayer == null)
            {
                throw new InvalidOperationException(template.name + " does not contain the " + layerName + " layer.");
            }

            var clonedStateMachine = CloneStateMachineIntoController(sourceLayer.stateMachine, target);

            target.AddLayer(new AnimatorControllerLayer
            {
                name = sourceLayer.name,
                avatarMask = sourceLayer.avatarMask,
                blendingMode = sourceLayer.blendingMode,
                defaultWeight = 1f,
                iKPass = sourceLayer.iKPass,
                syncedLayerAffectsTiming = sourceLayer.syncedLayerAffectsTiming,
                syncedLayerIndex = -1,
                stateMachine = clonedStateMachine
            });
            EditorUtility.SetDirty(target);
        }

        private static AnimatorStateMachine CloneStateMachineIntoController(
            AnimatorStateMachine source, AnimatorController targetController)
        {
            if (source == null)
            {
                throw new InvalidOperationException("Template layer has no state machine.");
            }

            var stateMap = new Dictionary<AnimatorState, AnimatorState>();
            var machineMap = new Dictionary<AnimatorStateMachine, AnimatorStateMachine>();
            var clone = CloneStateMachineRecursive(source, targetController, stateMap, machineMap);

            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(targetController));
            EditorUtility.SetDirty(targetController);
            return clone;
        }

        private static AnimatorStateMachine CloneStateMachineRecursive(
            AnimatorStateMachine source,
            AnimatorController targetController,
            Dictionary<AnimatorState, AnimatorState> stateMap,
            Dictionary<AnimatorStateMachine, AnimatorStateMachine> machineMap)
        {
            var clone = new AnimatorStateMachine
            {
                name = source.name,
                anyStatePosition = source.anyStatePosition,
                entryPosition = source.entryPosition,
                exitPosition = source.exitPosition,
                parentStateMachinePosition = source.parentStateMachinePosition
            };
            AssetDatabase.AddObjectToAsset(clone, targetController);
            machineMap[source] = clone;
            CopyStateMachineBehaviours(source, clone);

            var clonedStates = new List<ChildAnimatorState>();
            foreach (var child in source.states)
            {
                var sourceState = child.state;
                var clonedState = CloneState(sourceState, targetController);
                stateMap[sourceState] = clonedState;
                clonedStates.Add(new ChildAnimatorState
                {
                    position = child.position,
                    state = clonedState
                });
            }
            clone.states = clonedStates.ToArray();

            var clonedMachines = new List<ChildAnimatorStateMachine>();
            foreach (var child in source.stateMachines)
            {
                var clonedMachine = CloneStateMachineRecursive(child.stateMachine, targetController, stateMap, machineMap);
                clonedMachines.Add(new ChildAnimatorStateMachine
                {
                    position = child.position,
                    stateMachine = clonedMachine
                });
            }
            clone.stateMachines = clonedMachines.ToArray();

            foreach (var child in source.states)
            {
                var clonedState = stateMap[child.state];
                clonedState.transitions = child.state.transitions
                    .Select(transition => CloneStateTransition(transition, targetController, stateMap, machineMap))
                    .ToArray();
            }

            clone.anyStateTransitions = source.anyStateTransitions
                .Select(transition => CloneStateTransition(transition, targetController, stateMap, machineMap))
                .ToArray();

            clone.entryTransitions = source.entryTransitions
                .Select(transition => CloneAnimatorTransition(transition, targetController, stateMap, machineMap))
                .ToArray();

            foreach (var child in source.stateMachines)
            {
                var transitions = source.GetStateMachineTransitions(child.stateMachine)
                    .Select(transition => CloneAnimatorTransition(transition, targetController, stateMap, machineMap))
                    .ToArray();
                clone.SetStateMachineTransitions(machineMap[child.stateMachine], transitions);
            }

            if (source.defaultState != null && stateMap.TryGetValue(source.defaultState, out var defaultState))
            {
                clone.defaultState = defaultState;
            }

            return clone;
        }

        private static AnimatorState CloneState(AnimatorState source, AnimatorController targetController)
        {
            var clone = new AnimatorState
            {
                name = source.name,
                motion = CloneMotionIfNeeded(source.motion, targetController),
                speed = source.speed,
                cycleOffset = source.cycleOffset,
                mirror = source.mirror,
                iKOnFeet = source.iKOnFeet,
                writeDefaultValues = source.writeDefaultValues,
                tag = source.tag,
                speedParameter = source.speedParameter,
                cycleOffsetParameter = source.cycleOffsetParameter,
                mirrorParameter = source.mirrorParameter,
                timeParameter = source.timeParameter,
                speedParameterActive = source.speedParameterActive,
                cycleOffsetParameterActive = source.cycleOffsetParameterActive,
                mirrorParameterActive = source.mirrorParameterActive,
                timeParameterActive = source.timeParameterActive
            };
            AssetDatabase.AddObjectToAsset(clone, targetController);
            CopyStateBehaviours(source, clone);
            return clone;
        }

        private static Motion CloneMotionIfNeeded(Motion source, AnimatorController targetController)
        {
            if (!(source is BlendTree sourceTree)) return source;

            var clone = new BlendTree
            {
                name = sourceTree.name,
                blendType = sourceTree.blendType,
                blendParameter = sourceTree.blendParameter,
                blendParameterY = sourceTree.blendParameterY,
                minThreshold = sourceTree.minThreshold,
                maxThreshold = sourceTree.maxThreshold,
                useAutomaticThresholds = sourceTree.useAutomaticThresholds
            };
            AssetDatabase.AddObjectToAsset(clone, targetController);

            var children = sourceTree.children;
            for (var i = 0; i < children.Length; i++)
            {
                children[i].motion = CloneMotionIfNeeded(children[i].motion, targetController);
            }
            clone.children = children;
            return clone;
        }

        private static AnimatorStateTransition CloneStateTransition(
            AnimatorStateTransition source,
            AnimatorController targetController,
            IReadOnlyDictionary<AnimatorState, AnimatorState> stateMap,
            IReadOnlyDictionary<AnimatorStateMachine, AnimatorStateMachine> machineMap)
        {
            var clone = new AnimatorStateTransition
            {
                name = source.name,
                canTransitionToSelf = source.canTransitionToSelf,
                duration = source.duration,
                exitTime = source.exitTime,
                hasExitTime = source.hasExitTime,
                hasFixedDuration = source.hasFixedDuration,
                interruptionSource = source.interruptionSource,
                offset = source.offset,
                orderedInterruption = source.orderedInterruption,
                isExit = source.isExit,
                mute = source.mute,
                solo = source.solo
            };
            CopyTransitionDestination(source, clone, stateMap, machineMap);
            CopyConditions(source, clone);
            AssetDatabase.AddObjectToAsset(clone, targetController);
            return clone;
        }

        private static AnimatorTransition CloneAnimatorTransition(
            AnimatorTransition source,
            AnimatorController targetController,
            IReadOnlyDictionary<AnimatorState, AnimatorState> stateMap,
            IReadOnlyDictionary<AnimatorStateMachine, AnimatorStateMachine> machineMap)
        {
            var clone = new AnimatorTransition
            {
                name = source.name,
                isExit = source.isExit,
                mute = source.mute,
                solo = source.solo
            };
            CopyTransitionDestination(source, clone, stateMap, machineMap);
            CopyConditions(source, clone);
            AssetDatabase.AddObjectToAsset(clone, targetController);
            return clone;
        }

        private static void CopyTransitionDestination(
            AnimatorTransitionBase source,
            AnimatorTransitionBase clone,
            IReadOnlyDictionary<AnimatorState, AnimatorState> stateMap,
            IReadOnlyDictionary<AnimatorStateMachine, AnimatorStateMachine> machineMap)
        {
            if (source.destinationState != null)
            {
                clone.destinationState = stateMap.TryGetValue(source.destinationState, out var destination)
                    ? destination
                    : source.destinationState;
            }

            if (source.destinationStateMachine != null)
            {
                clone.destinationStateMachine = machineMap.TryGetValue(source.destinationStateMachine, out var destination)
                    ? destination
                    : source.destinationStateMachine;
            }
        }

        private static void CopyConditions(AnimatorTransitionBase source, AnimatorTransitionBase clone)
        {
            foreach (var condition in source.conditions)
            {
                clone.AddCondition(condition.mode, condition.threshold, condition.parameter);
            }
        }

        private static void CopyStateBehaviours(AnimatorState source, AnimatorState clone)
        {
            foreach (var behaviour in source.behaviours)
            {
                var copied = clone.AddStateMachineBehaviour(behaviour.GetType());
                EditorUtility.CopySerialized(behaviour, copied);
                copied.name = behaviour.name;
            }
        }

        private static void CopyStateMachineBehaviours(AnimatorStateMachine source, AnimatorStateMachine clone)
        {
            foreach (var behaviour in source.behaviours)
            {
                var copied = clone.AddStateMachineBehaviour(behaviour.GetType());
                EditorUtility.CopySerialized(behaviour, copied);
                copied.name = behaviour.name;
            }
        }

        private static void EnsureVrcLocomotionParameters(AnimatorController controller)
        {
            EnsureParameter(controller, "VelocityX", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "VelocityY", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "VelocityZ", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Grounded", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "Upright", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Seated", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, "AFK", AnimatorControllerParameterType.Bool);
            EnsureParameter(controller, Paws4Parameter, AnimatorControllerParameterType.Bool);
        }

        private static void EnsureParameter(
            AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            var existing = controller.parameters.FirstOrDefault(item => item.name == name);
            if (existing != null)
            {
                if (existing.type != type)
                {
                    throw new InvalidOperationException(
                        "Parameter conflict in " + controller.name + ": " + name
                        + " already exists as " + existing.type + ", but 4Paws requires " + type + ".");
                }
                return;
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = type
            });
            EditorUtility.SetDirty(controller);
        }

        private static bool IsVrcBuiltInLocomotionParameter(string name)
        {
            return name == "VelocityX"
                   || name == "VelocityY"
                   || name == "VelocityZ"
                   || name == "Grounded"
                   || name == "Upright"
                   || name == "Seated"
                   || name == "AFK";
        }

        private static AnimatorControllerParameter CloneParameter(AnimatorControllerParameter source)
        {
            return new AnimatorControllerParameter
            {
                name = source.name,
                type = source.type,
                defaultBool = source.defaultBool,
                defaultFloat = source.defaultFloat,
                defaultInt = source.defaultInt
            };
        }

        private static void ForceLayerWeight(AnimatorController controller, float weight, string layerName = null)
        {
            if (controller == null) return;
            var layers = controller.layers;
            for (var i = 0; i < layers.Length; i++)
            {
                if (layerName == null || layers[i].name == layerName)
                {
                    layers[i].defaultWeight = weight;
                }
            }
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        private static void RemoveBrokenTransitions(AnimatorController controller)
        {
            if (controller == null) return;
            var removed = 0;
            foreach (var layer in controller.layers)
            {
                removed += RemoveBrokenTransitions(layer.stateMachine);
            }

            if (removed > 0)
            {
                Debug.LogWarning("4Paws installer removed " + removed + " broken transition(s) from " + controller.name + ".");
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
            }
        }

        private static int RemoveBrokenTransitions(AnimatorStateMachine machine)
        {
            if (machine == null) return 0;
            var removed = 0;

            foreach (var transition in machine.anyStateTransitions.ToArray())
            {
                if (IsBrokenTransition(transition))
                {
                    machine.RemoveAnyStateTransition(transition);
                    removed++;
                }
            }

            foreach (var transition in machine.entryTransitions.ToArray())
            {
                if (transition.destinationState == null && transition.destinationStateMachine == null)
                {
                    machine.RemoveEntryTransition(transition);
                    removed++;
                }
            }

            foreach (var child in machine.states)
            {
                var state = child.state;
                if (state == null) continue;
                foreach (var transition in state.transitions.ToArray())
                {
                    if (IsBrokenTransition(transition))
                    {
                        state.RemoveTransition(transition);
                        removed++;
                    }
                }
            }

            foreach (var childMachine in machine.stateMachines)
            {
                removed += RemoveBrokenTransitions(childMachine.stateMachine);
            }

            return removed;
        }

        private static bool IsBrokenTransition(AnimatorStateTransition transition)
        {
            return transition != null
                   && !transition.isExit
                   && transition.destinationState == null
                   && transition.destinationStateMachine == null;
        }

        private void ConfigureAfkLayer(AnimatorController controller)
        {
            if (controller == null) return;

            var afkClip = LoadRequired<AnimationClip>(GetAfkClipPath());
            var changed = false;

            foreach (var layer in controller.layers)
            {
                if (!string.Equals(layer.name, AfkLayer, StringComparison.OrdinalIgnoreCase) || layer.stateMachine == null)
                {
                    continue;
                }

                changed |= AssignMotionToState(layer.stateMachine, AfkLayer, afkClip);
            }

            if (!changed) return;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static bool AssignMotionToState(AnimatorStateMachine machine, string stateName, Motion motion)
        {
            if (machine == null || motion == null) return false;
            var changed = false;

            foreach (var child in machine.states)
            {
                if (child.state == null) continue;
                if (!string.Equals(child.state.name, stateName, StringComparison.OrdinalIgnoreCase)) continue;
                if (child.state.motion == motion) continue;
                child.state.motion = motion;
                changed = true;
            }

            foreach (var childMachine in machine.stateMachines)
            {
                changed |= AssignMotionToState(childMachine.stateMachine, stateName, motion);
            }

            return changed;
        }

        private static void GuardTrackingRestoreTransitions(AnimatorController controller)
        {
            if (controller == null) return;

            var changed = 0;
            foreach (var layer in controller.layers)
            {
                if (layer.stateMachine == null) continue;
                if (string.Equals(layer.name, LocomotionLayer, StringComparison.OrdinalIgnoreCase)) continue;
                changed += GuardTrackingRestoreTransitions(layer.stateMachine);
            }

            if (changed <= 0) return;

            Debug.Log("4Paws installer guarded " + changed + " tracking restore transition(s) in " + controller.name + ".");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static int GuardTrackingRestoreTransitions(AnimatorStateMachine machine)
        {
            if (machine == null) return 0;

            var changed = 0;
            var restoreStates = machine.states
                .Select(child => child.state)
                .Where(IsHandTrackingRestoreState)
                .ToList();

            if (restoreStates.Count > 0)
            {
                foreach (var transition in machine.anyStateTransitions)
                {
                    if (restoreStates.Contains(transition.destinationState))
                    {
                        changed += AddPaws4OffCondition(transition);
                    }
                }

                foreach (var child in machine.states)
                {
                    var state = child.state;
                    if (state == null) continue;

                    foreach (var transition in state.transitions)
                    {
                        if (restoreStates.Contains(transition.destinationState))
                        {
                            changed += AddPaws4OffCondition(transition);
                        }
                    }
                }
            }

            foreach (var childMachine in machine.stateMachines)
            {
                changed += GuardTrackingRestoreTransitions(childMachine.stateMachine);
            }

            return changed;
        }

        private static int AddPaws4OffCondition(AnimatorStateTransition transition)
        {
            if (transition == null) return 0;
            if (transition.conditions.Any(condition => condition.parameter == Paws4Parameter)) return 0;

            transition.AddCondition(AnimatorConditionMode.IfNot, 0f, Paws4Parameter);
            EditorUtility.SetDirty(transition);
            return 1;
        }

        private static void GuardOriginalJumpFallTransitions(AnimatorController controller)
        {
            if (controller == null) return;

            var changed = 0;
            foreach (var layer in controller.layers)
            {
                if (layer.stateMachine == null) continue;
                if (string.Equals(layer.name, LocomotionLayer, StringComparison.OrdinalIgnoreCase)) continue;
                changed += GuardOriginalJumpFallTransitions(layer.stateMachine, false);
            }

            if (changed <= 0) return;

            Debug.Log("4Paws installer guarded " + changed + " original jump/fall transition(s) in " + controller.name + ".");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static int GuardOriginalJumpFallTransitions(AnimatorStateMachine machine, bool insideJumpFallMachine)
        {
            if (machine == null) return 0;

            var currentIsJumpFall = insideJumpFallMachine || IsJumpFallName(machine.name);
            var changed = 0;

            if (!currentIsJumpFall)
            {
                foreach (var transition in machine.anyStateTransitions)
                {
                    if (TransitionTargetsJumpFall(transition))
                    {
                        changed += AddPaws4OffCondition(transition);
                    }
                }

                foreach (var child in machine.states)
                {
                    var state = child.state;
                    if (state == null) continue;

                    foreach (var transition in state.transitions)
                    {
                        if (TransitionTargetsJumpFall(transition))
                        {
                            changed += AddPaws4OffCondition(transition);
                        }
                    }
                }
            }

            foreach (var childMachine in machine.stateMachines)
            {
                changed += GuardOriginalJumpFallTransitions(childMachine.stateMachine, currentIsJumpFall);
            }

            return changed;
        }

        private static bool TransitionTargetsJumpFall(AnimatorStateTransition transition)
        {
            if (transition == null || transition.isExit) return false;
            return IsJumpFallName(transition.destinationState != null ? transition.destinationState.name : null)
                   || IsJumpFallName(transition.destinationStateMachine != null ? transition.destinationStateMachine.name : null);
        }

        private static bool IsJumpFallName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("jump", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("fall", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("land", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsHandTrackingRestoreState(AnimatorState state)
        {
            if (state == null) return false;
            if (state.name == null || state.name.IndexOf("Restore", StringComparison.OrdinalIgnoreCase) < 0) return false;
            return state.behaviours.Any(IsHandTrackingRestoreBehaviour);
        }

        private static bool IsHandTrackingRestoreBehaviour(StateMachineBehaviour behaviour)
        {
            if (behaviour == null) return false;
            return GetIntLikeField(behaviour, "trackingLeftHand") == 1
                   || GetIntLikeField(behaviour, "trackingRightHand") == 1;
        }

        private static int GetIntLikeField(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null) return int.MinValue;

            var value = field.GetValue(target);
            if (value == null) return int.MinValue;
            if (value is int intValue) return intValue;
            if (value is Enum enumValue) return Convert.ToInt32(enumValue);
            return int.MinValue;
        }

        private Component CreateFullControllerFromTemplate(GameObject workingRoot)
        {
            var container = new GameObject("4Paws");
            container.transform.SetParent(workingRoot.transform, false);
            container.name = "4Paws";

            var templatePath = GetModeToggleTemplatePath();
            CopyFullControllerComponentsFromPrefab(templatePath, container);
            var cameraObject = CopyCameraChildFromPrefab(templatePath, container);
            var addedToggles = CopyToggleComponentsFromPrefab(templatePath, container);
            if (platform == Platform.Desktop && cameraMode == CameraMode.Manual)
            {
                addedToggles = addedToggles
                    .Concat(CopyToggleComponentsFromPrefab(ManualCameraTogglePrefabPath, container))
                    .ToArray();
            }
            RetargetCameraObjectToggles(addedToggles, cameraObject);
            NormalizePaws4Strings(container);

            var fullController = FindBestFullController(container, out _, out _);
            if (fullController == null)
            {
                throw new InvalidOperationException("The 4Paws full controller template does not contain a VRCFury Full Controller component.");
            }

            return fullController;
        }

        private void AddModeToggleToExistingFullController(GameObject target)
        {
            var templatePath = GetModeToggleTemplatePath();
            var cameraObject = CopyCameraChildFromPrefab(templatePath, target);
            var addedToggles = CopyToggleComponentsFromPrefab(templatePath, target);
            if (platform == Platform.Desktop && cameraMode == CameraMode.Manual)
            {
                addedToggles = addedToggles
                    .Concat(CopyToggleComponentsFromPrefab(ManualCameraTogglePrefabPath, target))
                    .ToArray();
            }
            RetargetCameraObjectToggles(addedToggles, cameraObject);
            NormalizePaws4Strings(target);
        }

        private static void CopyFullControllerComponentsFromPrefab(string prefabPath, GameObject target)
        {
            var prefab = LoadRequired<GameObject>(prefabPath);
            var components = prefab.GetComponents<Component>()
                .Where(component => component != null && GetFullControllerModel(component) != null)
                .ToArray();

            if (components.Length == 0)
            {
                throw new InvalidOperationException(prefab.name + " does not contain a VRCFury Full Controller component.");
            }

            foreach (var component in components)
            {
                CopyComponentTo(component, target);
            }
        }

        private Component[] CopyToggleComponentsFromPrefab(string prefabPath, GameObject target)
        {
            var prefab = LoadRequired<GameObject>(prefabPath);
            var components = prefab.GetComponents<Component>()
                .Where(component => component != null && IsVrcFuryToggleComponent(component))
                .Where(component => ShouldCopyToggleComponent(component, prefabPath))
                .ToArray();

            if (components.Length == 0)
            {
                throw new InvalidOperationException(prefab.name + " does not contain a VRCFury Toggle component.");
            }

            var addedComponents = new List<Component>();
            foreach (var component in components)
            {
                addedComponents.AddRange(CopyComponentTo(component, target));
            }
            return addedComponents.ToArray();
        }

        private bool ShouldCopyToggleComponent(Component component, string prefabPath)
        {
            var content = GetVrcFuryContent(component);
            var menuPath = GetMemberValue(content, "name") as string;
            var isCameraToggle = string.Equals(menuPath, "4Paws/Camera", StringComparison.OrdinalIgnoreCase);
            var isSitToggle = string.Equals(menuPath, "4Paws/Sit", StringComparison.OrdinalIgnoreCase);
            var isTailToggle = string.Equals(menuPath, "4Paws/TailChasing", StringComparison.OrdinalIgnoreCase);
            if (isSitToggle && !installSitToggle)
            {
                return false;
            }

            if (isTailToggle && !installTailChasingToggle)
            {
                return false;
            }

            if (isCameraToggle)
            {
                if (platform == Platform.Desktop
                    && cameraMode == CameraMode.Manual
                    && (string.Equals(prefabPath, DefaultTogglePrefabPath, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(prefabPath, DefaultGoTogglePrefabPath, StringComparison.OrdinalIgnoreCase)))
                {
                    return false;
                }
                return platform == Platform.Desktop && cameraMode == CameraMode.Manual;
            }

            if (ContainsCameraObjectToggle(content))
            {
                return platform == Platform.Desktop && cameraMode == CameraMode.Auto;
            }

            return true;
        }

        private static bool ContainsCameraObjectToggle(object value)
        {
            return ContainsStringValue(value, "4Paws_camera", new HashSet<object>())
                   || ContainsStringValue(value, "Camera", new HashSet<object>());
        }

        private static bool ContainsStringValue(object value, string needle, HashSet<object> visited)
        {
            if (value == null) return false;
            if (value is string text) return text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
            if (value is UnityEngine.Object) return false;

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return false;
            if (!visited.Add(value)) return false;

            if (value is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    if (ContainsStringValue(item, needle, visited)) return true;
                }
                return false;
            }

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var field in type.GetFields(flags))
            {
                if (field.IsStatic) continue;
                if (ContainsStringValue(field.GetValue(value), needle, visited)) return true;
            }

            foreach (var property in type.GetProperties(flags))
            {
                if (!property.CanRead || property.GetIndexParameters().Length > 0) continue;
                try
                {
                    if (ContainsStringValue(property.GetValue(value, null), needle, visited)) return true;
                }
                catch
                {
                    // Some managed references expose editor-only getters that can throw.
                }
            }

            return false;
        }

        private static Component[] CopyComponentTo(Component component, GameObject target)
        {
            var before = target.GetComponents<Component>();
            UnityEditorInternal.ComponentUtility.CopyComponent(component);
            UnityEditorInternal.ComponentUtility.PasteComponentAsNew(target);
            var added = target.GetComponents<Component>().Except(before).ToArray();
            foreach (var item in added)
            {
                NormalizePaws4Strings(item);
                EditorUtility.SetDirty(item);
            }
            return added;
        }

        private static GameObject AddPrefabChild(GameObject root, GameObject prefab)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null) instance = Instantiate(prefab);
            instance.transform.SetParent(root.transform, false);
            NormalizePaws4Strings(instance);
            return instance;
        }

        private GameObject CopyCameraChildFromPrefab(string prefabPath, GameObject target)
        {
            if (target == null || platform != Platform.Desktop || cameraMode == CameraMode.None)
            {
                return null;
            }

            var existing = FindCameraObject(target);
            if (existing != null)
            {
                ApplyScaledCameraTransform(existing, target);
                return existing;
            }

            var prefab = LoadRequired<GameObject>(prefabPath);
            var source = FindCameraObject(prefab);
            if (source == null) return null;

            var instance = Instantiate(source);
            instance.name = source.name;
            instance.transform.SetParent(target.transform, false);
            ApplyScaledCameraTransform(instance, target);
            NormalizePaws4Strings(instance);
            EditorUtility.SetDirty(instance);
            return instance;
        }

        private static void ApplyScaledCameraTransform(GameObject cameraObject, GameObject installTarget)
        {
            if (cameraObject == null) return;

            cameraObject.transform.localPosition = GetScaledCameraPosition(installTarget);
            cameraObject.transform.localRotation = Quaternion.identity;
            cameraObject.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(cameraObject);
        }

        private static Vector3 GetScaledCameraPosition(GameObject target)
        {
            var descriptor = FindNearestAvatarDescriptor(target);
            var viewPosition = GetAvatarViewPosition(descriptor);
            if (viewPosition.y <= 0.01f)
            {
                return FallbackCameraPosition;
            }

            return new Vector3(
                0f,
                viewPosition.y * CameraHeightFromViewY,
                viewPosition.y * CameraForwardFromViewY);
        }

        private static Vector3 GetAvatarViewPosition(Component descriptor)
        {
            if (descriptor == null) return Vector3.zero;

            var value = GetMemberValue(descriptor, "ViewPosition");
            if (value is Vector3 viewPosition)
            {
                return viewPosition;
            }

            value = GetMemberValue(descriptor, "viewPosition");
            return value is Vector3 camelCaseViewPosition
                ? camelCaseViewPosition
                : Vector3.zero;
        }

        private static Component FindNearestAvatarDescriptor(GameObject target)
        {
            if (target == null) return null;

            var current = target.transform;
            while (current != null)
            {
                var descriptor = current.GetComponents<Component>()
                    .FirstOrDefault(component => component != null && component.GetType().Name == "VRCAvatarDescriptor");
                if (descriptor != null) return descriptor;
                current = current.parent;
            }

            return FindAvatarDescriptor(target);
        }

        private static GameObject FindCameraObject(GameObject root)
        {
            if (root == null) return null;
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                var child = transform.gameObject;
                if (child == root) continue;
                if (string.Equals(child.name, "Camera", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(child.name, "4Paws_camera", StringComparison.OrdinalIgnoreCase)
                    || child.GetComponent<Camera>() != null)
                {
                    return child;
                }
            }
            return null;
        }

        private static void RetargetCameraObjectToggles(IEnumerable<Component> components, GameObject cameraObject)
        {
            if (cameraObject == null || components == null) return;
            foreach (var component in components)
            {
                var content = GetVrcFuryContent(component);
                if (RetargetCameraObjectToggles(content, cameraObject, new HashSet<object>()))
                {
                    EditorUtility.SetDirty(component);
                }
            }
        }

        private static bool RetargetCameraObjectToggles(object value, GameObject cameraObject, HashSet<object> visited)
        {
            if (value == null || cameraObject == null) return false;
            if (value is string || value is UnityEngine.Object) return false;
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return false;
            if (!visited.Add(value)) return false;

            var changed = false;
            if (type.Name == "ObjectToggleAction")
            {
                SetMemberValue(value, "obj", cameraObject);
                changed = true;
            }

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var field in type.GetFields(flags))
            {
                if (field.IsStatic) continue;
                changed |= RetargetCameraObjectToggles(field.GetValue(value), cameraObject, visited);
            }

            foreach (var property in type.GetProperties(flags))
            {
                if (!property.CanRead || property.GetIndexParameters().Length > 0) continue;
                try
                {
                    changed |= RetargetCameraObjectToggles(property.GetValue(value, null), cameraObject, visited);
                }
                catch
                {
                    // Some managed reference getters throw in older Unity/VRCFury versions.
                }
            }

            if (value is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    changed |= RetargetCameraObjectToggles(item, cameraObject, visited);
                }
            }

            return changed;
        }

        private static Component FindBestFullController(
            GameObject root, out AnimatorController baseController, out AnimatorController actionController)
        {
            baseController = null;
            actionController = null;
            if (root == null) return null;

            var fullControllers = root.GetComponentsInChildren<Component>(true)
                .Where(component => component != null && GetFullControllerModel(component) != null)
                .ToArray();

            Component best = null;
            foreach (var component in fullControllers)
            {
                var currentBase = GetFullControllerEntry(component, BaseLayerType);
                if (currentBase == null) continue;

                best = component;
                baseController = currentBase;
                actionController = GetFullControllerEntry(component, ActionLayerType);
                break;
            }

            return best;
        }

        private static object GetFullControllerModel(Component component)
        {
            if (component == null) return null;

            var type = component.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = type.GetField("content", flags);
            var value = field != null ? field.GetValue(component) : null;
            if (IsFullControllerModel(value)) return value;

            var property = type.GetProperty("content", flags);
            value = property != null && property.CanRead ? property.GetValue(component, null) : null;
            if (IsFullControllerModel(value)) return value;

            try
            {
                var serialized = new SerializedObject(component);
                var content = serialized.FindProperty("content");
                value = content != null ? content.managedReferenceValue : null;
                if (IsFullControllerModel(value)) return value;
            }
            catch
            {
                // Some third-party components cannot be serialized safely here.
            }

            return null;
        }

        private static bool IsFullControllerModel(object value)
        {
            return value != null
                   && value.GetType().Name == "FullController"
                   && value.GetType().FullName != null
                   && value.GetType().FullName.IndexOf("FullController", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVrcFuryToggleComponent(Component component)
        {
            var content = GetVrcFuryContent(component);
            return content != null && content.GetType().Name.IndexOf("Toggle", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static object GetVrcFuryContent(Component component)
        {
            if (component == null) return null;
            var type = component.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = type.GetField("content", flags);
            var value = field != null ? field.GetValue(component) : null;
            if (value != null) return value;

            var property = type.GetProperty("content", flags);
            value = property != null && property.CanRead ? property.GetValue(component, null) : null;
            if (value != null) return value;

            try
            {
                var content = new SerializedObject(component).FindProperty("content");
                return content != null ? content.managedReferenceValue : null;
            }
            catch
            {
                return null;
            }
        }

        private static AnimatorController GetFullControllerEntry(Component component, int layerType)
        {
            var model = GetFullControllerModel(component);
            var controllers = GetControllerEntries(model);
            if (controllers == null) return null;

            foreach (var entry in controllers)
            {
                if (entry == null || GetEntryLayerType(entry) != layerType) continue;
                return GetEntryController(entry);
            }
            return null;
        }

        private static void SetFullControllerEntry(Component component, AnimatorController controller, int layerType)
        {
            if (component == null) throw new InvalidOperationException("VRCFury Full Controller is missing.");
            if (controller == null) throw new InvalidOperationException("Generated controller is missing.");

            var model = GetFullControllerModel(component);
            var controllers = GetControllerEntries(model);
            if (controllers == null)
            {
                throw new InvalidOperationException("Could not read VRCFury Full Controller entries.");
            }

            object entry = null;
            foreach (var item in controllers)
            {
                if (item != null && GetEntryLayerType(item) == layerType)
                {
                    entry = item;
                    break;
                }
            }

            if (entry == null)
            {
                entry = Activator.CreateInstance(GetListElementType(controllers.GetType()));
                SetEntryLayerType(entry, layerType);
                controllers.Add(entry);
            }
            else
            {
                for (var i = controllers.Count - 1; i >= 0; i--)
                {
                    var item = controllers[i];
                    if (ReferenceEquals(item, entry)) continue;
                    if (item != null && GetEntryLayerType(item) == layerType)
                    {
                        controllers.RemoveAt(i);
                    }
                }
            }

            SetEntryController(entry, controller);
            EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static IList GetControllerEntries(object fullControllerModel)
        {
            if (fullControllerModel == null) return null;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = fullControllerModel.GetType().GetField("controllers", flags);
            if (field != null) return field.GetValue(fullControllerModel) as IList;
            var property = fullControllerModel.GetType().GetProperty("controllers", flags);
            return property != null ? property.GetValue(fullControllerModel, null) as IList : null;
        }

        private static int GetEntryLayerType(object entry)
        {
            var value = GetMemberValue(entry, "type");
            if (value == null) return -1;
            return Convert.ToInt32(value);
        }

        private static void SetEntryLayerType(object entry, int layerType)
        {
            var memberType = GetMemberType(entry, "type");
            object value = layerType;
            if (memberType != null && memberType.IsEnum)
            {
                value = Enum.ToObject(memberType, layerType);
            }
            SetMemberValue(entry, "type", value);
        }

        private static AnimatorController GetEntryController(object entry)
        {
            var wrapper = GetMemberValue(entry, "controller");
            if (wrapper == null) return null;

            var objRef = GetMemberValue(wrapper, "objRef") as RuntimeAnimatorController;
            var controller = objRef as AnimatorController;
            if (controller != null) return controller;

            var id = GetMemberValue(wrapper, "id") as string;
            if (string.IsNullOrEmpty(id)) return null;

            var separator = id.IndexOf('|');
            var path = separator >= 0 ? id.Substring(separator + 1) : id;
            return path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)
                ? AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
                : null;
        }

        private static void SetEntryController(object entry, AnimatorController controller)
        {
            var wrapper = GetMemberValue(entry, "controller");
            var wrapperType = GetMemberType(entry, "controller");
            if (wrapper == null && wrapperType != null)
            {
                wrapper = Activator.CreateInstance(wrapperType);
                SetMemberValue(entry, "controller", wrapper);
            }
            if (wrapper == null) throw new InvalidOperationException("Could not set VRCFury controller entry.");

            SetMemberValue(wrapper, "objRef", controller);
            if (GetMemberType(wrapper, "id") == typeof(string))
            {
                SetMemberValue(wrapper, "id", BuildVrcFuryObjectId(controller));
            }
        }

        private static string BuildVrcFuryObjectId(UnityEngine.Object asset)
        {
            if (asset == null) return string.Empty;
            var path = AssetDatabase.GetAssetPath(asset).Replace('\\', '/');
            if (string.IsNullOrEmpty(path)) return string.Empty;

            var guid = AssetDatabase.AssetPathToGUID(path);
            return string.IsNullOrEmpty(guid) ? path : guid + "|" + path;
        }

        private static void MakePrefabInstanceEditable(GameObject target)
        {
            if (target == null) return;

            var instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(target);
            if (instanceRoot == null)
            {
                instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(target);
            }
            if (instanceRoot == null) return;
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(instanceRoot)) return;

            PrefabUtility.UnpackPrefabInstance(
                instanceRoot,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
        }

        private static void VerifySavedPrefabReferences(
            string prefabPath,
            AnimatorController generatedBase,
            AnimatorController generatedAction)
        {
            if (string.IsNullOrEmpty(prefabPath)) return;

            var absolutePath = Path.GetFullPath(prefabPath);
            if (!File.Exists(absolutePath)) return;

            var yaml = File.ReadAllText(absolutePath);
            VerifySavedPrefabReference(yaml, generatedBase, prefabPath, "Base");
            if (generatedAction != null)
            {
                VerifySavedPrefabReference(yaml, generatedAction, prefabPath, "Action");
            }
        }

        private static void VerifySavedPrefabReference(
            string yaml,
            AnimatorController controller,
            string prefabPath,
            string layerName)
        {
            if (controller == null) return;

            var path = AssetDatabase.GetAssetPath(controller).Replace('\\', '/');
            var guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;

            if (yaml != null && yaml.Contains(guid)) return;

            throw new InvalidOperationException(
                "The patched prefab was saved, but the VRCFury Full Controller did not keep the generated "
                + layerName + " controller reference. Prefab: " + prefabPath
                + "\nExpected controller: " + path
                + "\nThis usually means the source avatar has the locomotion VRCFury component inside a nested prefab variant.");
        }

        private static void EnsureFullControllerGlobalParam(Component component, string param)
        {
            var model = GetFullControllerModel(component);
            if (model == null) throw new InvalidOperationException("VRCFury Full Controller is missing.");

            var globals = GetMemberValue(model, "globalParams") as IList;
            if (globals == null)
            {
                throw new InvalidOperationException("Could not read VRCFury Global Parameters.");
            }
            if (!globals.Cast<object>().Any(item => string.Equals(item as string, param, StringComparison.Ordinal)))
            {
                globals.Add(param);
            }
            EditorUtility.SetDirty(component);
        }

        private void ApplyFixWriteDefaults(GameObject root)
        {
            if (fixWriteDefaults == FixWriteDefaultsOption.Disabled) return;
            if (root == null) return;

            var vrcFuryType = FindLoadedType("VF.Model.VRCFury");
            var fixWriteDefaultsType = FindLoadedType("VF.Model.Feature.FixWriteDefaults");
            if (vrcFuryType == null || fixWriteDefaultsType == null)
            {
                throw new InvalidOperationException(
                    "VRCFury Fix Write Defaults is not available in this project. Import or update VRCFury first.");
            }

            var component = root.GetComponents<Component>()
                .FirstOrDefault(item =>
                    item != null
                    && item.GetType().FullName == "VF.Model.VRCFury"
                    && GetVrcFuryContent(item) != null
                    && GetVrcFuryContent(item).GetType().FullName == "VF.Model.Feature.FixWriteDefaults");

            if (component == null)
            {
                component = root.AddComponent(vrcFuryType);
            }

            var content = Activator.CreateInstance(fixWriteDefaultsType);
            var modeField = fixWriteDefaultsType.GetField(
                "mode",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (modeField == null)
            {
                throw new InvalidOperationException("Could not configure VRCFury Fix Write Defaults mode.");
            }

            modeField.SetValue(content, Enum.Parse(modeField.FieldType, GetVrcFuryWriteDefaultsModeName(fixWriteDefaults)));
            SetMemberValue(component, "content", content);
            EditorUtility.SetDirty(component);
            EditorUtility.SetDirty(root);
        }

        private static string GetVrcFuryWriteDefaultsModeName(FixWriteDefaultsOption option)
        {
            switch (option)
            {
                case FixWriteDefaultsOption.Auto:
                    return "Auto";
                case FixWriteDefaultsOption.ForceOn:
                    return "ForceOn";
                case FixWriteDefaultsOption.ForceOff:
                    return "ForceOff";
                default:
                    return "Disabled";
            }
        }

        private static Type FindLoadedType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }

        private static object GetMemberValue(object target, string name)
        {
            if (target == null) return null;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = target.GetType().GetField(name, flags);
            if (field != null) return field.GetValue(target);
            var property = target.GetType().GetProperty(name, flags);
            return property != null && property.CanRead ? property.GetValue(target, null) : null;
        }

        private static void SetMemberValue(object target, string name, object value)
        {
            if (target == null) return;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = target.GetType().GetField(name, flags);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }
            var property = target.GetType().GetProperty(name, flags);
            if (property != null && property.CanWrite)
            {
                property.SetValue(target, value, null);
            }
        }

        private static Type GetMemberType(object target, string name)
        {
            if (target == null) return null;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var field = target.GetType().GetField(name, flags);
            if (field != null) return field.FieldType;
            var property = target.GetType().GetProperty(name, flags);
            return property != null ? property.PropertyType : null;
        }

        private static Type GetListElementType(Type listType)
        {
            while (listType != null)
            {
                if (listType.IsGenericType) return listType.GetGenericArguments()[0];
                listType = listType.BaseType;
            }
            throw new InvalidOperationException("Could not detect VRCFury controller entry type.");
        }

        private static Component FindAvatarDescriptor(GameObject root)
        {
            return root == null
                ? null
                : root.GetComponentsInChildren<Component>(true)
                    .FirstOrDefault(component => component != null && component.GetType().Name == "VRCAvatarDescriptor");
        }

        private static bool HasAvatarDescriptor(GameObject value)
        {
            return FindAvatarDescriptor(value) != null;
        }

        private static AnimatorController GetDescriptorController(Component descriptor, string layerName)
        {
            foreach (var layer in EnumerateDescriptorLayers(descriptor))
            {
                if (!string.Equals(GetLayerTypeName(layer), layerName, StringComparison.Ordinal)) continue;
                var isDefault = GetMemberValue(layer, "isDefault");
                if (isDefault is bool defaultLayer && defaultLayer) continue;
                var controller = GetMemberValue(layer, "animatorController") as RuntimeAnimatorController;
                return controller as AnimatorController;
            }
            return null;
        }

        private static void ClearDescriptorController(Component descriptor, string layerName)
        {
            if (descriptor == null) return;
            foreach (var fieldName in new[] { "baseAnimationLayers", "specialAnimationLayers" })
            {
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var field = descriptor.GetType().GetField(fieldName, flags);
                var array = field != null ? field.GetValue(descriptor) as Array : null;
                if (array == null) continue;

                var changed = false;
                for (var i = 0; i < array.Length; i++)
                {
                    var layer = array.GetValue(i);
                    if (!string.Equals(GetLayerTypeName(layer), layerName, StringComparison.Ordinal)) continue;
                    SetMemberValue(layer, "isDefault", true);
                    SetMemberValue(layer, "animatorController", null);
                    array.SetValue(layer, i);
                    changed = true;
                }

                if (changed)
                {
                    field.SetValue(descriptor, array);
                    EditorUtility.SetDirty(descriptor);
                }
            }
        }

        private static IEnumerable<object> EnumerateDescriptorLayers(Component descriptor)
        {
            if (descriptor == null) yield break;
            foreach (var fieldName in new[] { "baseAnimationLayers", "specialAnimationLayers" })
            {
                var layers = GetMemberValue(descriptor, fieldName) as IEnumerable;
                if (layers == null) continue;
                foreach (var layer in layers)
                {
                    if (layer != null) yield return layer;
                }
            }
        }

        private static string GetLayerTypeName(object layer)
        {
            var typeValue = GetMemberValue(layer, "type");
            return typeValue != null ? typeValue.ToString() : string.Empty;
        }

        private GameObject ResolveInstallSource(
            GameObject selectedAvatar,
            bool updateExistingPatch,
            out string backupPath,
            out string installName)
        {
            if (!updateExistingPatch)
            {
                installName = selectedAvatar.name;
                backupPath = SaveOriginalAvatarBackup(selectedAvatar);
                return selectedAvatar;
            }

            backupPath = FindBackupPathForPatchedAvatar(selectedAvatar);
            if (string.IsNullOrEmpty(backupPath))
            {
                throw new InvalidOperationException(
                    "This looks like an existing 4Paws patched avatar, but its original backup was not found in:\n"
                    + outputFolder
                    + "\n\nTo update this avatar safely, select the original unpatched avatar or restore the missing Backup_*_before_4Paws.prefab.");
            }

            var backup = AssetDatabase.LoadAssetAtPath<GameObject>(backupPath);
            if (backup == null)
            {
                throw new InvalidOperationException("The original backup prefab could not be loaded:\n" + backupPath);
            }

            installName = GetOriginalNameFromBackupPath(backupPath);
            return backup;
        }

        private string FindBackupPathForPatchedAvatar(GameObject patchedAvatar)
        {
            if (patchedAvatar == null) return string.Empty;
            var folder = outputFolder.TrimEnd('/', '\\').Replace('\\', '/');
            var candidates = GetOriginalNameCandidatesForPatchedAvatar(patchedAvatar)
                .Select(SanitizeFileName)
                .Where(item => !string.IsNullOrEmpty(item))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (var candidate in candidates)
            {
                var exactPath = folder + "/Backup_" + candidate + "_before_4Paws.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(exactPath) != null) return exactPath;
            }

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var fileName = Path.GetFileNameWithoutExtension(path);
                var backupOriginalName = SanitizeFileName(GetOriginalNameFromBackupPath(path));
                if (fileName.StartsWith("Backup_", StringComparison.OrdinalIgnoreCase)
                    && fileName.EndsWith("_before_4Paws", StringComparison.OrdinalIgnoreCase)
                    && candidates.Any(candidate => string.Equals(candidate, backupOriginalName, StringComparison.OrdinalIgnoreCase)))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private static IEnumerable<string> GetOriginalNameCandidatesForPatchedAvatar(GameObject patchedAvatar)
        {
            if (patchedAvatar == null) yield break;

            foreach (var candidate in GetOriginalNameCandidatesFromPatchedName(patchedAvatar.name))
            {
                yield return candidate;
            }

            var prefabPath = GetExistingPatchedPrefabPath(patchedAvatar);
            if (!string.IsNullOrEmpty(prefabPath))
            {
                var prefabName = Path.GetFileNameWithoutExtension(prefabPath);
                foreach (var candidate in GetOriginalNameCandidatesFromPatchedName(prefabName))
                {
                    yield return candidate;
                }
            }
        }

        private static IEnumerable<string> GetOriginalNameCandidatesFromPatchedName(string patchedName)
        {
            var baseName = GetOriginalNameFromPatchedName(patchedName);
            if (string.IsNullOrEmpty(baseName)) yield break;

            yield return baseName;

            var withoutDuplicateSuffix = StripUnityDuplicateSuffix(baseName);
            if (!string.Equals(withoutDuplicateSuffix, baseName, StringComparison.Ordinal))
            {
                yield return withoutDuplicateSuffix;
            }
        }

        private static string StripUnityDuplicateSuffix(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            if (value.EndsWith(")", StringComparison.Ordinal))
            {
                var open = value.LastIndexOf(" (", StringComparison.Ordinal);
                if (open >= 0)
                {
                    var numberText = value.Substring(open + 2, value.Length - open - 3);
                    if (int.TryParse(numberText, out _))
                    {
                        return value.Substring(0, open);
                    }
                }
            }

            var lastSpace = value.LastIndexOf(' ');
            if (lastSpace > 0)
            {
                var numberText = value.Substring(lastSpace + 1);
                if (int.TryParse(numberText, out _))
                {
                    return value.Substring(0, lastSpace);
                }
            }

            return value;
        }

        private static string GetOriginalNameFromPatchedName(string patchedName)
        {
            return !string.IsNullOrEmpty(patchedName)
                   && patchedName.StartsWith("4Paws_", StringComparison.OrdinalIgnoreCase)
                ? patchedName.Substring("4Paws_".Length)
                : patchedName;
        }

        private static string GetOriginalNameFromBackupPath(string backupPath)
        {
            var fileName = Path.GetFileNameWithoutExtension(backupPath);
            if (fileName.StartsWith("Backup_", StringComparison.OrdinalIgnoreCase))
            {
                fileName = fileName.Substring("Backup_".Length);
            }
            if (fileName.EndsWith("_before_4Paws", StringComparison.OrdinalIgnoreCase))
            {
                fileName = fileName.Substring(0, fileName.Length - "_before_4Paws".Length);
            }
            return fileName;
        }

        private static bool IsPatched4PawsAvatar(GameObject value)
        {
            if (value == null) return false;
            if (value.name.StartsWith("4Paws_", StringComparison.OrdinalIgnoreCase)) return true;
            if (HasChildNamed(value, "4Paws")) return true;
            if (HasChildNamed(value, "4Paws_camera")) return true;

            var descriptor = FindAvatarDescriptor(value);
            var descriptorBase = GetDescriptorController(descriptor, "Base");
            var descriptorAction = GetDescriptorController(descriptor, "Action");
            if (ControllerHasLayer(descriptorBase, LocomotionLayer) || ControllerHasLayer(descriptorAction, AfkLayer)) return true;

            var fullController = FindBestFullController(value, out var detectedBase, out var detectedAction);
            if (ControllerHasLayer(detectedBase, LocomotionLayer) || ControllerHasLayer(detectedAction, AfkLayer)) return true;

            return fullController != null
                   && string.Equals(fullController.gameObject.name, "4Paws", StringComparison.Ordinal)
                   && FullControllerHasGlobalParam(fullController, Paws4Parameter);
        }

        private static bool HasChildNamed(GameObject root, string childName)
        {
            return root != null
                   && root.GetComponentsInChildren<Transform>(true)
                       .Any(item => string.Equals(item.name, childName, StringComparison.Ordinal));
        }

        private static bool FullControllerHasGlobalParam(Component component, string param)
        {
            var model = GetFullControllerModel(component);
            var globalParams = GetMemberValue(model, "globalParams") as System.Collections.IEnumerable;
            if (globalParams == null) return false;

            foreach (var item in globalParams)
            {
                if (string.Equals(item as string, param, StringComparison.Ordinal)) return true;
            }

            return false;
        }

        private static bool ControllerHasLayer(AnimatorController controller, string layerName)
        {
            return controller != null
                   && controller.layers.Any(layer => string.Equals(layer.name, layerName, StringComparison.Ordinal));
        }

        private static GameObject CreateWorkingAvatar(GameObject source, out bool loadedPrefabContents)
        {
            var path = AssetDatabase.GetAssetPath(source);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                loadedPrefabContents = true;
                return PrefabUtility.LoadPrefabContents(path);
            }

            loadedPrefabContents = false;
            var clone = Instantiate(source);
            clone.name = source.name;
            return clone;
        }

        private string SaveOriginalAvatarBackup(GameObject source)
        {
            if (source == null) return string.Empty;

            var backupPath = AssetDatabase.GenerateUniqueAssetPath(
                outputFolder.TrimEnd('/', '\\').Replace('\\', '/')
                + "/Backup_" + SanitizeFileName(source.name) + "_before_4Paws.prefab");

            var sourcePath = AssetDatabase.GetAssetPath(source);
            if (!string.IsNullOrEmpty(sourcePath) && sourcePath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                if (!AssetDatabase.CopyAsset(sourcePath, backupPath))
                {
                    throw new InvalidOperationException("Failed to create original avatar backup:\n" + sourcePath);
                }
                return backupPath;
            }

            if (PrefabUtility.SaveAsPrefabAsset(source, backupPath) == null)
            {
                throw new InvalidOperationException("Failed to create original avatar backup:\n" + backupPath);
            }

            return backupPath;
        }

        private static GameObject AddPatchedAvatarToScene(GameObject patchedPrefab, GameObject source)
        {
            if (patchedPrefab == null || source == null) return null;

            var instance = PrefabUtility.InstantiatePrefab(patchedPrefab) as GameObject;
            if (instance == null) instance = Instantiate(patchedPrefab);

            Undo.RegisterCreatedObjectUndo(instance, "Add 4Paws patched avatar to scene");
            instance.transform.position = source.transform.position + new Vector3(0f, 0f, PatchedSceneOffsetZ);
            instance.transform.rotation = source.transform.rotation;
            instance.transform.localScale = source.transform.localScale;
            instance.SetActive(true);
            return instance;
        }

        private static string GetExistingPatchedPrefabPath(GameObject selectedAvatar)
        {
            if (selectedAvatar == null) return string.Empty;

            var directPath = AssetDatabase.GetAssetPath(selectedAvatar);
            if (!string.IsNullOrEmpty(directPath)
                && directPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                return directPath.Replace('\\', '/');
            }

            var source = PrefabUtility.GetCorrespondingObjectFromSource(selectedAvatar);
            var sourcePath = AssetDatabase.GetAssetPath(source);
            return !string.IsNullOrEmpty(sourcePath)
                   && sourcePath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                ? sourcePath.Replace('\\', '/')
                : string.Empty;
        }

        private sealed class SceneTransformSnapshot
        {
            public GameObject InstanceRoot;
            public UnityEngine.SceneManagement.Scene Scene;
            public Transform Parent;
            public int SiblingIndex;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 LocalScale;
            public string Name;
            public bool ActiveSelf;
        }

        private static SceneTransformSnapshot CaptureSceneTransform(GameObject selectedAvatar)
        {
            if (selectedAvatar == null || !IsSceneObject(selectedAvatar)) return null;

            var instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(selectedAvatar) ?? selectedAvatar;
            return new SceneTransformSnapshot
            {
                InstanceRoot = instanceRoot,
                Scene = instanceRoot.scene,
                Parent = instanceRoot.transform.parent,
                SiblingIndex = instanceRoot.transform.GetSiblingIndex(),
                Position = instanceRoot.transform.position,
                Rotation = instanceRoot.transform.rotation,
                LocalScale = instanceRoot.transform.localScale,
                Name = instanceRoot.name,
                ActiveSelf = instanceRoot.activeSelf
            };
        }

        private static void PreserveUpdatedPrefabRootTransform(string prefabPath, SceneTransformSnapshot transformSnapshot)
        {
            if (string.IsNullOrEmpty(prefabPath) || transformSnapshot == null) return;

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.position = transformSnapshot.Position;
                root.transform.rotation = transformSnapshot.Rotation;
                root.transform.localScale = transformSnapshot.LocalScale;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject ReplaceUpdatedSceneInstance(GameObject selectedAvatar, GameObject patchedPrefab, SceneTransformSnapshot transformSnapshot)
        {
            if (patchedPrefab == null) return null;

            var instanceRoot = transformSnapshot != null && transformSnapshot.InstanceRoot != null
                ? transformSnapshot.InstanceRoot
                : (selectedAvatar != null ? (PrefabUtility.GetNearestPrefabInstanceRoot(selectedAvatar) ?? selectedAvatar) : null);
            if (instanceRoot == null || !IsSceneObject(instanceRoot)) return null;

            var scene = transformSnapshot != null && transformSnapshot.Scene.IsValid()
                ? transformSnapshot.Scene
                : instanceRoot.scene;
            var instance = PrefabUtility.InstantiatePrefab(patchedPrefab) as GameObject;
            if (instance == null) instance = Instantiate(patchedPrefab);
            if (instance == null) return null;

            Undo.RegisterCreatedObjectUndo(instance, "Replace 4Paws patched avatar in scene");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance, scene);

            if (transformSnapshot != null)
            {
                instance.name = transformSnapshot.Name;
                instance.transform.SetParent(transformSnapshot.Parent, true);
                instance.transform.position = transformSnapshot.Position;
                instance.transform.rotation = transformSnapshot.Rotation;
                instance.transform.localScale = transformSnapshot.LocalScale;
                instance.SetActive(transformSnapshot.ActiveSelf);
            }
            else
            {
                instance.transform.position = instanceRoot.transform.position;
                instance.transform.rotation = instanceRoot.transform.rotation;
                instance.transform.localScale = instanceRoot.transform.localScale;
            }

            Undo.DestroyObjectImmediate(instanceRoot);

            if (transformSnapshot != null)
            {
                var maxSiblingIndex = transformSnapshot.Parent != null
                    ? transformSnapshot.Parent.childCount - 1
                    : scene.rootCount - 1;
                instance.transform.SetSiblingIndex(Mathf.Clamp(transformSnapshot.SiblingIndex, 0, Mathf.Max(0, maxSiblingIndex)));
            }

            EditorUtility.SetDirty(instance);
            return instance;
        }

        private static GameObject FindAvatarRoot(GameObject selected)
        {
            if (selected == null) return null;
            if (!IsSceneObject(selected)) return selected;

            var current = selected.transform;
            while (current != null)
            {
                if (HasAvatarDescriptorExact(current.gameObject)) return current.gameObject;
                current = current.parent;
            }
            return selected;
        }

        private static GameObject ResolveAvatarRoot(GameObject selected)
        {
            if (selected == null) return null;

            if (IsSceneObject(selected))
            {
                var current = selected.transform;
                while (current != null)
                {
                    if (HasAvatarDescriptorExact(current.gameObject)) return current.gameObject;
                    current = current.parent;
                }

                var descriptor = FindAvatarDescriptor(selected);
                if (descriptor != null) return descriptor.gameObject;
            }
            else if (HasAvatarDescriptorExact(selected))
            {
                return selected;
            }
            else
            {
                var descriptor = FindAvatarDescriptor(selected);
                if (descriptor != null) return descriptor.gameObject;
            }

            return null;
        }

        private static bool HasAvatarDescriptorExact(GameObject value)
        {
            return value != null && value.GetComponents<Component>()
                .Any(component => component != null && component.GetType().Name == "VRCAvatarDescriptor");
        }

        private static bool IsSceneObject(GameObject value)
        {
            return value != null && value.scene.IsValid() && value.scene.isLoaded;
        }

        private static T LoadRequired<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("Missing required 4Paws asset:\n" + path);
            }
            return asset;
        }

        private static void NormalizePaws4Strings(GameObject root)
        {
            if (root == null) return;
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                NormalizePaws4Strings(component);
            }
        }

        private static void NormalizePaws4Strings(Component component)
        {
            if (component == null) return;
            try
            {
                var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                var enterChildren = true;
                var changed = false;
                while (property.Next(enterChildren))
                {
                    enterChildren = true;
                    if (property.propertyType != SerializedPropertyType.String) continue;
                    if (property.stringValue == "4paws")
                    {
                        property.stringValue = Paws4Parameter;
                        changed = true;
                    }
                }
                if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            catch
            {
                // Ignore unrelated third-party components.
            }
        }

        private static string SanitizeFileName(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(value.Select(character =>
                invalid.Contains(character) ? '_' : character).ToArray());
            return string.IsNullOrWhiteSpace(cleaned) ? "Avatar" : cleaned;
        }

        private static string AppendLine(string value, string line)
        {
            return string.IsNullOrEmpty(value) ? line : value + "\n" + line;
        }

        private static void EnsureAssetFolder(string folder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (folder != "Assets" && !folder.StartsWith("Assets/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Output Folder must be inside Assets.");
            }

            var parts = folder.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif