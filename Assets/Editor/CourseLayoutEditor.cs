using UnityEditor;
using UnityEngine;

namespace SignalRun.Editor
{
    [CustomEditor(typeof(CourseLayout))]
    internal sealed class CourseLayoutEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Use Move in Scene to place markers and Scale on X/Y to resize platforms. Geometry is read when the scene starts.", MessageType.Info);
            if (GUILayout.Button("Frame Level"))
            {
                var layout = (CourseLayout)target;
                SurvivalLayoutEditor.FrameArena(layout.transform, layout.ReadCourse().Width);
            }
        }
    }
}
