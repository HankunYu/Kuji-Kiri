using UnityEditor;
using UnityEngine;

namespace KujiKiri.Editor
{
    public class DatasetManagerTab
    {
        private StaticGestureDataset _staticDataset;
        private DynamicGestureDataset _dynamicDataset;
        private Vector2 _scrollPosition;

        public void OnGUI()
        {
            EditorGUILayout.LabelField("Dataset Manager", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _staticDataset = (StaticGestureDataset)EditorGUILayout.ObjectField(
                "Static Dataset", _staticDataset, typeof(StaticGestureDataset), false);
            _dynamicDataset = (DynamicGestureDataset)EditorGUILayout.ObjectField(
                "Dynamic Dataset", _dynamicDataset, typeof(DynamicGestureDataset), false);

            EditorGUILayout.Space();
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            if (_staticDataset != null)
                DrawStaticDatasetInfo();
            if (_dynamicDataset != null)
                DrawDynamicDatasetInfo();

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            DrawJsonControls();
        }

        private void DrawStaticDatasetInfo()
        {
            EditorGUILayout.LabelField("Static Gesture Dataset", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Total samples: {_staticDataset.SampleCount}");

            foreach (var label in _staticDataset.GetDistinctLabels())
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"  {label.Name}: {_staticDataset.GetSampleCountForLabel(label)} samples");
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    if (EditorUtility.DisplayDialog("Remove Samples",
                        $"Remove all samples with label '{label.Name}'?", "Yes", "No"))
                    {
                        _staticDataset.RemoveSamplesWithLabel(label);
                        EditorUtility.SetDirty(_staticDataset);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            if (_staticDataset.SampleCount > 0)
            {
                EditorGUILayout.Space();
                var lastSample = _staticDataset.Samples[_staticDataset.SampleCount - 1];
                GesturePreviewDrawer.DrawHandPreview(lastSample.Snapshot, "Last Sample Preview");
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Clear All Static Samples"))
            {
                if (EditorUtility.DisplayDialog("Clear Dataset", "Remove all static samples?", "Yes", "No"))
                {
                    _staticDataset.Clear();
                    EditorUtility.SetDirty(_staticDataset);
                }
            }
            EditorGUILayout.Space();
        }

        private void DrawDynamicDatasetInfo()
        {
            EditorGUILayout.LabelField("Dynamic Gesture Dataset", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Total sequences: {_dynamicDataset.SequenceCount}");

            foreach (var label in _dynamicDataset.GetDistinctLabels())
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"  {label.Name}: {_dynamicDataset.GetSequenceCountForLabel(label)} sequences");
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    if (EditorUtility.DisplayDialog("Remove Sequences",
                        $"Remove all sequences with label '{label.Name}'?", "Yes", "No"))
                    {
                        _dynamicDataset.RemoveSequencesWithLabel(label);
                        EditorUtility.SetDirty(_dynamicDataset);
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Clear All Dynamic Sequences"))
            {
                if (EditorUtility.DisplayDialog("Clear Dataset", "Remove all dynamic sequences?", "Yes", "No"))
                {
                    _dynamicDataset.Clear();
                    EditorUtility.SetDirty(_dynamicDataset);
                }
            }
            EditorGUILayout.Space();
        }

        private void DrawJsonControls()
        {
            EditorGUILayout.LabelField("Import / Export", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(_staticDataset == null);
            if (GUILayout.Button("Export Static JSON"))
                ExportStaticJson();
            if (GUILayout.Button("Import Static JSON"))
                ImportStaticJson();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(_dynamicDataset == null);
            if (GUILayout.Button("Export Dynamic JSON"))
                ExportDynamicJson();
            if (GUILayout.Button("Import Dynamic JSON"))
                ImportDynamicJson();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }

        private void ExportStaticJson()
        {
            string path = EditorUtility.SaveFilePanel("Export Static Dataset", "", "static_gestures", "json");
            if (string.IsNullOrEmpty(path)) return;
            string json = GestureDatasetJsonUtility.ExportStaticDataset(_staticDataset);
            System.IO.File.WriteAllText(path, json);
            Debug.Log($"[KujiKiri] Exported static dataset to {path}");
        }

        private void ImportStaticJson()
        {
            string path = EditorUtility.OpenFilePanel("Import Static Dataset", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            string json = System.IO.File.ReadAllText(path);
            GestureDatasetJsonUtility.ImportStaticDataset(_staticDataset, json);
            EditorUtility.SetDirty(_staticDataset);
            Debug.Log($"[KujiKiri] Imported static dataset from {path}");
        }

        private void ExportDynamicJson()
        {
            string path = EditorUtility.SaveFilePanel("Export Dynamic Dataset", "", "dynamic_gestures", "json");
            if (string.IsNullOrEmpty(path)) return;
            string json = GestureDatasetJsonUtility.ExportDynamicDataset(_dynamicDataset);
            System.IO.File.WriteAllText(path, json);
            Debug.Log($"[KujiKiri] Exported dynamic dataset to {path}");
        }

        private void ImportDynamicJson()
        {
            string path = EditorUtility.OpenFilePanel("Import Dynamic Dataset", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            string json = System.IO.File.ReadAllText(path);
            GestureDatasetJsonUtility.ImportDynamicDataset(_dynamicDataset, json);
            EditorUtility.SetDirty(_dynamicDataset);
            Debug.Log($"[KujiKiri] Imported dynamic dataset from {path}");
        }
    }
}
