using UnityEditor;
using UnityEngine;

namespace KujiKiri.Editor
{
    public static class GesturePreviewDrawer
    {
        // Bone chains: each array is a connected chain of joint indices
        // Joint order: Wrist(0), Palm(1), Thumb(2-5), Index(6-10),
        //              Middle(11-15), Ring(16-20), Little(21-25)
        private static readonly int[][] BoneChains =
        {
            new[] { 0, 2, 3, 4, 5 },          // Thumb
            new[] { 0, 6, 7, 8, 9, 10 },      // Index
            new[] { 0, 11, 12, 13, 14, 15 },  // Middle
            new[] { 0, 16, 17, 18, 19, 20 },  // Ring
            new[] { 0, 21, 22, 23, 24, 25 },  // Little
        };

        public static void DrawHandPreview(HandSnapshot snapshot, string title = "Hand Preview")
        {
            if (snapshot == null) return;

            EditorGUILayout.LabelField(title, EditorStyles.miniLabel);
            Rect rect = GUILayoutUtility.GetRect(200, 200);

            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f));

            // Find bounds
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);

            for (int i = 0; i < HandSnapshot.JointCount; i++)
            {
                Vector3 pos = snapshot.Joints[i].Position;
                if (pos.x < min.x) min.x = pos.x;
                if (pos.y < min.y) min.y = pos.y;
                if (pos.x > max.x) max.x = pos.x;
                if (pos.y > max.y) max.y = pos.y;
            }

            float scale = Mathf.Max(max.x - min.x, max.y - min.y);
            if (scale < 0.001f) scale = 1f;

            const float padding = 20f;
            float drawSize = Mathf.Min(rect.width, rect.height) - padding * 2f;

            Vector2 MapToScreen(int jointIndex)
            {
                Vector3 pos = snapshot.Joints[jointIndex].Position;
                float nx = (pos.x - min.x) / scale;
                float ny = (pos.y - min.y) / scale;
                return new Vector2(
                    rect.x + padding + nx * drawSize,
                    rect.y + rect.height - padding - ny * drawSize);
            }

            Handles.BeginGUI();
            Color prevColor = Handles.color;

            // Draw bones
            Handles.color = new Color(0.3f, 0.8f, 0.3f, 0.8f);
            foreach (var chain in BoneChains)
            {
                for (int i = 0; i < chain.Length - 1; i++)
                {
                    Handles.DrawLine(MapToScreen(chain[i]), MapToScreen(chain[i + 1]));
                }
            }

            // Draw joints
            Handles.color = Color.white;
            for (int i = 0; i < HandSnapshot.JointCount; i++)
            {
                Handles.DrawSolidDisc(MapToScreen(i), Vector3.forward, 2f);
            }

            Handles.color = prevColor;
            Handles.EndGUI();
        }
    }
}
