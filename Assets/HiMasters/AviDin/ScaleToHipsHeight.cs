using UnityEngine;
using VRC.SDKBase;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class ScaleToHipsHeight : MonoBehaviour, IEditorOnly
{
    [Header("Objects")]
   
    [SerializeField] private Transform object1;
    [SerializeField] private Transform object2;

    [Header("scale")]
    [SerializeField] private float currentHipsHeight;

    // Спрацьовує при додаванні префаба, зміні ієрархії або значень у полі
    private void OnValidate()
    {
        ApplyHipsScale();
    }

    /// <summary>
    /// Знаходить Hips та застосовує рівномірний скейл до вказаних об'єктів
    /// </summary>
    public void ApplyHipsScale()
    {
        // Шукаємо Animator у батьківських об'єктах
        Animator animator = GetComponentInParent<Animator>();

        if (animator == null) return;

        if (!animator.isHuman)
        {
            Debug.LogWarning($"[ScaleToHipsHeight] Аватар у {animator.name} не є Humanoid!", this);
            return;
        }

        Transform hipsTransform = animator.GetBoneTransform(HumanBodyBones.Head);

        if (hipsTransform != null)
        {
            float localHeadHeight = Mathf.Abs(animator.transform.InverseTransformPoint(hipsTransform.position).y);
            currentHipsHeight = Mathf.Max(0.01f, localHeadHeight * 0.6f);
            Vector3 targetScale = Vector3.one * currentHipsHeight;

            // Применяємо рівномірний скейл до обох об'єктів (якщо вони призначені)
            ScaleSingleObject(object1, targetScale);
            ScaleSingleObject(object2, targetScale);
        }
    }

    private void ScaleSingleObject(Transform target, Vector3 scale)
    {
        if (target != null)
        {
            target.localScale = scale;
        }
    }
}

// Кастомна кнопка в Inspector та відображення полі тільки для читання
#if UNITY_EDITOR
[CustomEditor(typeof(ScaleToHipsHeight))]
public class ScaleToHipsHeightEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ScaleToHipsHeight script = (ScaleToHipsHeight)target;

        GUILayout.Space(10);

        if (GUILayout.Button("Update Scale", GUILayout.Height(30)))
        {
            // Записуємо історію для можливості скасування (Ctrl+Z)
            Undo.RegisterFullObjectHierarchyUndo(script.gameObject, "Scale Objects to Hips");
            script.ApplyHipsScale();
            EditorUtility.SetDirty(script.gameObject);
        }
    }
}
#endif