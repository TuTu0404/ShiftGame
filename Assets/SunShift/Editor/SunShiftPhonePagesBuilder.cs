using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunShift.Editor
{
    public static class SunShiftPhonePagesBuilder
    {
        static readonly SunShiftPhoneApp[] Apps =
            { SunShiftPhoneApp.Food, SunShiftPhoneApp.Browser, SunShiftPhoneApp.Store };

        public static void EnsurePages(SunShiftPhoneApps apps)
        {
            if (apps == null || Application.isPlaying) return;
            var device = apps.GetComponent<SunShiftPhoneUI>().device;
            if (device == null) return;

            foreach (var app in Apps)
            {
                if (apps.FindTicketPage(app) != null) continue;
                var path = "Assets/SunShift/Resources/" + SunShiftPhoneApps.TicketPageResource(app) + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError($"找不到手机页面预制体 {path}", apps);
                    continue;
                }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, device);
                instance.SetActive(false);
                var rect = (RectTransform)instance.transform;
                rect.localScale = new Vector3(device.rect.width / rect.rect.width, device.rect.height / rect.rect.height, 1);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
                Undo.RegisterCreatedObjectUndo(instance, "保存手机应用页面");
                EditorSceneManager.MarkSceneDirty(apps.gameObject.scene);
            }
        }
    }
}
