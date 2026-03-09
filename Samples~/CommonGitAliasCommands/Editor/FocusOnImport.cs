#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor.Demo
{
    [InitializeOnLoad]
    public class SampleImportNotifier
    {
        private const string SessionKey = "TerminalSampleImported";

        static SampleImportNotifier()
        {
            if (!SessionState.GetBool(SessionKey, false))
            {
                EditorApplication.delayCall += FocusOnSample;
            }
        }

        private static void FocusOnSample()
        {
            string[] guids = AssetDatabase.FindAssets($"t:MonoScript {nameof(SampleImportNotifier)}");
            if (guids.Length == 0) 
            return;

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            string folderPath = Path.GetDirectoryName(path);

            Object folder = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
            if (folder != null)
            {
                EditorGUIUtility.PingObject(folder);
                Selection.activeObject = folder;
                Debug.Log($"<b>Unity Terminal:</b> Git Commands Sample imported successfully at {folderPath}");

                SessionState.SetBool(SessionKey, true);
            }
        }
    }
}
#endif