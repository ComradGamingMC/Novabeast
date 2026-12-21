using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

#if VRC_SDK_VRCSDK3
using VRC.SDK3.Avatars.ScriptableObjects;
#endif

public class CustomEmoteAdder : EditorWindow
{
    private class SlotData
    {
        public int slot;
        public string currentName = "";
        public AnimationClip currentAnim;
        public AudioClip currentAudio;

        public string newName = "";
        public AnimationClip newAnim;
        public AudioClip newAudio;
        public bool hasChanges;
        public bool isExpanded;
    }

    private List<SlotData> slots = new List<SlotData>();
    private Vector2 scrollPos;

    private const string actionPath = "Assets/Syncdances/DLCContent/Controller/Sync_ActionLayerDLC.controller";
    private const string fxPath = "Assets/Syncdances/DLCContent/Controller/Sync_FXDLC.controller";

    private AnimatorController actionLayer;
    private AnimatorController fxLayer;
    private Dictionary<int, VRCExpressionsMenu> menus = new Dictionary<int, VRCExpressionsMenu>();

    [MenuItem("Kinimara/CustomEmotes")]
    public static void OpenWindow()
    {
        GetWindow<CustomEmoteAdder>("Custom Emotes");
    }

    private void OnEnable()
    {
        LoadAssets();
        LoadAllSlots();
    }

    private void LoadAssets()
    {
        actionLayer = AssetDatabase.LoadAssetAtPath<AnimatorController>(actionPath);
        fxLayer = AssetDatabase.LoadAssetAtPath<AnimatorController>(fxPath);

        menus[1]  = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>("Assets/SyncDances/Menu/CustomEmotes 1-8.asset");
        menus[9]  = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>("Assets/SyncDances/Menu/CustomEmotes 9-16.asset");
        menus[17] = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>("Assets/SyncDances/Menu/CustomEmotes 17-24.asset");
    }

    private void LoadAllSlots()
    {
        slots.Clear();
        for (int i = 1; i <= 24; i++)
        {
            var data = new SlotData { slot = i };

            int menuBase = ((i - 1) / 8) * 8 + 1;
            if (menus.TryGetValue(menuBase, out var menu) && menu != null)
            {
                int idx = (i - 1) % 8;
                if (idx < menu.controls.Count)
                    data.currentName = menu.controls[idx].name;
            }

            var layer = actionLayer?.layers.FirstOrDefault(l => l.name == "SyncEmotes");
            if (layer != null)
            {
                var state = layer.stateMachine.states.FirstOrDefault(s => s.state.name == "CUSTOM EMOTE " + i);
                if (state.state != null)
                    data.currentAnim = state.state.motion as AnimationClip;
            }

            int audioSlot = GetAudioSlot(i);
            var musicLayer = fxLayer?.layers.FirstOrDefault(l => l.name == "SyncDancesMusic");
            if (musicLayer != null)
            {
                var musicState = musicLayer.stateMachine.states.FirstOrDefault(s => s.state.name == "MusicAll_ON");
                if (musicState.state != null)
                {
                    foreach (var beh in musicState.state.behaviours)
                    {
                        var field = beh.GetType().GetField("Clips", BindingFlags.Public | BindingFlags.Instance);
                        if (field?.FieldType == typeof(AudioClip[]))
                        {
                            var clips = (AudioClip[])field.GetValue(beh);
                            if (audioSlot < clips.Length)
                                data.currentAudio = clips[audioSlot];
                            break;
                        }
                    }
                }
            }

            slots.Add(data);
        }
    }

    void OnGUI()
    {
        GUILayout.Label("Custom Emotes - Clock on the arrow to add your emotes there", EditorStyles.boldLabel);

        if (actionLayer == null || fxLayer == null)
        {
            EditorGUILayout.HelpBox("error loading the controllers, please make sure the syncdances folders is in the assets folder.", MessageType.Error);
            if (GUILayout.Button("reload Assets")) 
            {
                LoadAssets();
                LoadAllSlots();
            }
            return;
        }

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];

            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            s.isExpanded = EditorGUILayout.Foldout(s.isExpanded, $"Slot {s.slot}");
            GUILayout.Label(s.currentName.Length > 0 ? s.currentName : "(empty)", GUILayout.Width(150));
            GUILayout.Label(s.currentAnim ? s.currentAnim.name : "(no anim)", GUILayout.Width(130));
            GUILayout.Label(s.currentAudio ? s.currentAudio.name : "(no audio)", GUILayout.Width(130));
            EditorGUILayout.EndHorizontal();

            if (s.isExpanded)
            {
                EditorGUILayout.Space(5);
                string newN = EditorGUILayout.TextField("Menu name", s.newName);
                AnimationClip newA = EditorGUILayout.ObjectField("Animation Clip", s.newAnim, typeof(AnimationClip), false) as AnimationClip;
                AudioClip newAud = EditorGUILayout.ObjectField("Audio Clip", s.newAudio, typeof(AudioClip), false) as AudioClip;

                EditorGUILayout.Space(8);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Apply to this slot", GUILayout.Width(160)))
                    ApplySingleSlot(i);

                GUI.backgroundColor = Color.red;
                if (GUILayout.Button("Clear slot", GUILayout.Width(130)))
                {
                    if (EditorUtility.DisplayDialog("Clear slot", $"¿Are you sure you want to reset Slot {s.slot}?", "yep", "nah"))
                        ClearSlot(i);
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();

                // Actualizar datos
                if (newN != s.newName || newA != s.newAnim || newAud != s.newAudio)
                {
                    s.newName = newN;
                    s.newAnim = newA;
                    s.newAudio = newAud;
                    s.hasChanges = true;
                    slots[i] = s;
                }
            }

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();

        GUILayout.Space(10);
        if (GUILayout.Button("Apply all the changes", GUILayout.Height(40)))
        {
            ApplyAllChanges();
        }
    }

    private void ApplySingleSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        ApplyChangesToSlot(slots[index]);
        LoadAllSlots();
        Debug.Log($" Slot {slots[index].slot} updated");
    }

    private void ClearSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        int slot = slots[index].slot;

        string stateName = "CUSTOM EMOTE " + slot;
        int audioSlot = GetAudioSlot(slot);

        // Limpiar Animación
        var layer = actionLayer?.layers.FirstOrDefault(l => l.name == "SyncEmotes");
        if (layer != null)
        {
            var stateOpt = layer.stateMachine.states.FirstOrDefault(st => st.state.name == stateName);
            if (stateOpt.state != null)
            {
                Undo.RecordObject(actionLayer, "Clear anim");
                stateOpt.state.motion = null;
                EditorUtility.SetDirty(actionLayer);
            }
        }

        // Limpiar Audio
        var musicLayer = fxLayer?.layers.FirstOrDefault(l => l.name == "SyncDancesMusic");
        if (musicLayer != null)
        {
            var musicStateOpt = musicLayer.stateMachine.states.FirstOrDefault(st => st.state.name == "MusicAll_ON");
            if (musicStateOpt.state != null)
            {
                foreach (var beh in musicStateOpt.state.behaviours)
                {
                    var field = beh.GetType().GetField("Clips", BindingFlags.Public | BindingFlags.Instance);
                    if (field != null && field.FieldType == typeof(AudioClip[]))
                    {
                        var clips = (AudioClip[])field.GetValue(beh);
                        if (audioSlot < clips.Length)
                        {
                            Undo.RecordObject(fxLayer, "Clear audio");
                            clips[audioSlot] = null;
                            field.SetValue(beh, clips);
                            EditorUtility.SetDirty(fxLayer);
                            break;
                        }
                    }
                }
            }
        }

        int menuBase = ((slot - 1) / 8) * 8 + 1;
        if (menus.TryGetValue(menuBase, out var menu) && menu != null)
        {
            int idx = (slot - 1) % 8;
            if (idx < menu.controls.Count)
            {
                Undo.RecordObject(menu, "Clear name");
                menu.controls[idx].name = "";
                EditorUtility.SetDirty(menu);
            }
        }

        AssetDatabase.SaveAssets();
        LoadAllSlots();
        Debug.Log($"️Slot {slot} clear");
    }

    private void ApplyAllChanges()
    {
        bool anyChange = false;
        foreach (var s in slots.Where(x => x.hasChanges))
        {
            ApplyChangesToSlot(s);
            anyChange = true;
        }

        if (anyChange)
        {
            AssetDatabase.SaveAssets();
            LoadAllSlots();
            Debug.Log("Everything done");
        }
    }

    private void ApplyChangesToSlot(SlotData s)
    {
        int audioSlot = GetAudioSlot(s.slot);
        string stateName = "CUSTOM EMOTE " + s.slot;

        if (!string.IsNullOrEmpty(s.newName))
        {
            int menuBase = ((s.slot - 1) / 8) * 8 + 1;
            if (menus.TryGetValue(menuBase, out var menu) && menu != null)
            {
                int idx = (s.slot - 1) % 8;
                if (idx < menu.controls.Count)
                {
                    Undo.RecordObject(menu, "Change name");
                    menu.controls[idx].name = s.newName;
                    EditorUtility.SetDirty(menu);
                }
            }
        }

        if (s.newAnim != null)
        {
            var layer = actionLayer?.layers.FirstOrDefault(l => l.name == "SyncEmotes");
            if (layer != null)
            {
                var stateOpt = layer.stateMachine.states.FirstOrDefault(st => st.state.name == stateName);
                if (stateOpt.state != null)
                {
                    Undo.RecordObject(actionLayer, "Change anim");
                    stateOpt.state.motion = s.newAnim;
                    EditorUtility.SetDirty(actionLayer);
                }
            }
        }

        if (s.newAudio != null)
        {
            var musicLayer = fxLayer?.layers.FirstOrDefault(l => l.name == "SyncDancesMusic");
            if (musicLayer != null)
            {
                var musicStateOpt = musicLayer.stateMachine.states.FirstOrDefault(st => st.state.name == "MusicAll_ON");
                if (musicStateOpt.state != null)
                {
                    foreach (var beh in musicStateOpt.state.behaviours)
                    {
                        var field = beh.GetType().GetField("Clips", BindingFlags.Public | BindingFlags.Instance);
                        if (field != null && field.FieldType == typeof(AudioClip[]))
                        {
                            var clips = (AudioClip[])field.GetValue(beh);
                            if (audioSlot < clips.Length)
                            {
                                Undo.RecordObject(fxLayer, "Change audio");
                                clips[audioSlot] = s.newAudio;
                                field.SetValue(beh, clips);
                                EditorUtility.SetDirty(fxLayer);
                                break;
                            }
                        }
                    }
                }
            }
        }
    }

    int GetAudioSlot(int slot)
    {
        if (slot >= 1 && slot <= 8) return 52 + slot;
        else return 57 + slot;
    }
}