using UnityEditor;
using UnityEngine;

namespace SignalRun.Editor
{
    [CustomEditor(typeof(SurvivalLayout))]
    internal sealed class SurvivalLayoutEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Move markers in Scene. Scale rectangles on X/Y to resize them. Positions snap to pixels when read by the simulation.", MessageType.Info);
            if (GUILayout.Button("Frame Arena"))
            {
                var layout = (SurvivalLayout)target;
                FrameArena(layout.transform, layout.ReadCourse().Width);
            }
        }

        internal static void FrameArena(Transform root, float widthInPixels)
        {
            var view = SceneView.lastActiveSceneView;
            if (!view)
                view = EditorWindow.GetWindow<SceneView>();

            view.Show();
            view.Focus();
            // A newly opened or docked Scene tab needs a layout pass before framing.
            EditorApplication.delayCall += () =>
            {
                if (!view || !root)
                    return;

                float width = widthInPixels / SurvivalLayout.PixelsPerUnit;
                var bounds = new Bounds(root.TransformPoint(new Vector3(width / 2, -5, 0)),
                    new Vector3(width, 14, 1));
                view.in2DMode = true;
                view.drawGizmos = true;
                view.Frame(bounds, true);
                view.Repaint();
            };
        }
    }
}

