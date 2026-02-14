using UnityEditor;
using UnityEngine;

namespace KujiKiri.Editor
{
    public class GestureStudioWindow : EditorWindow
    {
        private enum Tab
        {
            Recorder,
            Training,
            DatasetManager
        }

        private Tab _currentTab = Tab.Recorder;
        private GestureRecorderTab _recorderTab;
        private DatasetManagerTab _datasetManagerTab;

        [MenuItem("Window/KujiKiri/Gesture Studio")]
        public static void ShowWindow()
        {
            var window = GetWindow<GestureStudioWindow>("Gesture Studio");
            window.minSize = new Vector2(400, 500);
        }

        private void OnEnable()
        {
            _recorderTab = new GestureRecorderTab();
            _datasetManagerTab = new DatasetManagerTab();
        }

        private void OnGUI()
        {
            DrawTabBar();
            EditorGUILayout.Space(4);

            switch (_currentTab)
            {
                case Tab.Recorder:
                    _recorderTab?.OnGUI();
                    break;
                case Tab.Training:
                    MlpTrainerTab.OnGUI();
                    break;
                case Tab.DatasetManager:
                    _datasetManagerTab?.OnGUI();
                    break;
            }
        }

        private void DrawTabBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Toggle(_currentTab == Tab.Recorder, "Recorder", EditorStyles.toolbarButton))
                _currentTab = Tab.Recorder;
            if (GUILayout.Toggle(_currentTab == Tab.Training, "Training", EditorStyles.toolbarButton))
                _currentTab = Tab.Training;
            if (GUILayout.Toggle(_currentTab == Tab.DatasetManager, "Dataset", EditorStyles.toolbarButton))
                _currentTab = Tab.DatasetManager;

            EditorGUILayout.EndHorizontal();
        }

        private void OnDestroy()
        {
            _recorderTab?.OnDestroy();
        }
    }
}
