using UnityEditor;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public static class StyleSheetUtils
    {
        public static VisualElement AddStyleSheet(this VisualElement visualElement, params string[] styleSheetNames)
        {
            for (int i = 0; i < styleSheetNames.Length; i++)
            {
                StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(PathUtils.ResolveAssetRelativePath($"Editor/StyleSheets/{styleSheetNames[i]}"));
                visualElement.styleSheets.Add(styleSheet);
            }

            return visualElement;
        }

        public static VisualElement AddClasses(this VisualElement visualElement, params string[] classNames)
        {
            for (int i = 0; i < classNames.Length; i++)
                visualElement.AddToClassList(classNames[i]);

            return visualElement;
        }
    }
}