using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
[CustomEditor(typeof(CameraManager))]
public class CameraManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawDefaultInspector();
        
        CameraManager manager = (CameraManager)target;
        
        SerializedProperty levelsToMoveProperty = serializedObject.FindProperty("editorLevelsToMove");
        
        EditorGUILayout.Space();
        
        EditorGUILayout.LabelField("Camera Movement", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(levelsToMoveProperty, new GUIContent("Levels to Move"));
        serializedObject.ApplyModifiedProperties();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Move Camera Up"))
        {
            manager.MoveCameraUp();
        }
        
        if (GUILayout.Button("Move Camera Down"))
        {
            manager.MoveCameraDown();
        }
        
        EditorGUILayout.EndHorizontal();
        
        if (GUILayout.Button("Reset Camera Position"))
        {
            manager.ResetCameraPosition();
        }
    }
}
#endif