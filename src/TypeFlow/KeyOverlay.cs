using System.Collections.Generic;
using UnityEngine;

namespace TypeFlow
{
    internal sealed class KeyOverlay
    {
        private static readonly string[] Rows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        private const float KeySize = 26;
        private const float Step = 31;
        private const float PressDuration = 0.17f;
        private static readonly Color32 IdleKey = new Color32(19, 22, 40, 210);
        private static readonly Color32 PressedKey = new Color32(255, 211, 130, 255);
        private static readonly Color32 IdleLabel = new Color32(220, 225, 240, 255);
        private readonly Dictionary<char, float> lastPress = new Dictionary<char, float>();
        private readonly GUIContent label = new GUIContent();
        private GUIStyle style;

        public void Reset() => lastPress.Clear();

        public void Press(char key) => lastPress[key] = Time.unscaledTime;

        public void Draw(Font font)
        {
            if (font == null)
                return;
            if (style == null || style.font != font)
                style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, font = font, fontSize = 15, padding = new RectOffset()
                };

            float scale = Mathf.Clamp(Screen.height / 900f, 0.7f, 1.65f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                const float left = 24;
                float top = Screen.height / scale - 4 * Step - 19;
                for (int row = 0; row < Rows.Length; row++)
                {
                    string keys = Rows[row];
                    for (int column = 0; column < keys.Length; column++)
                    {
                        char key = keys[column];
                        DrawKey(new Rect(left + row * 12 + column * Step, top + row * Step, KeySize, KeySize),
                            key, char.ToUpperInvariant(key).ToString());
                    }
                }
                DrawKey(new Rect(left + 78, top + 3 * Step, 5 * Step - 5, KeySize), ' ', "SPACE");
            }
            finally
            {
                GUI.matrix = previous;
            }
        }

        private void DrawKey(Rect bounds, char key, string text)
        {
            bool pressed = lastPress.TryGetValue(key, out float time) && Time.unscaledTime - time < PressDuration;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                pressed ? PressedKey : IdleKey, 0, 5);
            style.normal.textColor = pressed ? IdleKey : IdleLabel;
            label.text = text;
            GUI.Label(bounds, label, style);
        }
    }
}
