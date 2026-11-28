using UnityEngine;

namespace TypeFlow
{
    internal sealed class ChartHud
    {
        private GUIStyle passage;
        private GUIStyle preview;
        private readonly GUIContent textContent = new GUIContent();
        private const int NormalFontSize = 46;
        private static readonly Color32 ActiveColor = new Color32(255, 211, 130, 255);
        private static readonly Color32 ErrorColor = new Color32(255, 133, 142, 255);

        public void Draw(BeatSequence sequence)
        {
            var gameUi = scrUIController.instance;
            var levelTitle = gameUi != null ? gameUi.txtLevelName : null;
            Font gameFont = levelTitle != null ? levelTitle.font : null;
            if (gameFont == null)
                return;
            if (passage == null || passage.font != gameFont)
                CreateStyles(gameFont);

            float scale = Mathf.Clamp(Screen.height / 900f, 0.72f, 1.65f);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                float width = Mathf.Min(1160, Screen.width / scale - 64);
                float left = (Screen.width / scale - width) / 2;
                const float top = 145;
                var text = sequence.Passage;
                var sentences = sequence.Sentences;
                Rect currentLine = new Rect(left, top, width, 67);
                if (sequence.Complete)
                    DrawLine(currentLine, "PASSAGE COMPLETE", passage);
                else
                    DrawCurrentSentence(currentLine, sequence);
                if (sentences.End < sentences.PreviewEnd)
                {
                    string next = text.Substring(sentences.End, sentences.PreviewEnd - sentences.End);
                    DrawLine(new Rect(left, top + 61, width, 65), next, preview);
                }
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawCurrentSentence(Rect bounds, BeatSequence sequence)
        {
            string text = sequence.Passage;
            var sentence = sequence.Sentences;
            char current = sequence.Next.Value;
            bool wrong = sequence.LastWrongKey.HasValue;
            string prefix = text.Substring(sentence.Start, sequence.Position - sentence.Start);
            if (current != ' ')
            {
                string suffix = text.Substring(sequence.Position + 1, sentence.End - sequence.Position - 1);
                string color = wrong ? "#FF858E" : "#FFD382";
                DrawLine(bounds, prefix + $"<color={color}>{current}</color>" + suffix, passage);
                return;
            }

            string line = text.Substring(sentence.Start, sentence.End - sentence.Start);
            float lineWidth = DrawLine(bounds, line, passage);
            textContent.text = prefix;
            float spaceStart = bounds.center.x - lineWidth / 2 + passage.CalcSize(textContent).x;
            textContent.text = "x x";
            float spacedWidth = passage.CalcSize(textContent).x;
            textContent.text = "xx";
            float markerWidth = Mathf.Max(3, spacedWidth - passage.CalcSize(textContent).x);
            GUI.DrawTexture(new Rect(spaceStart, bounds.center.y + passage.fontSize * 0.25f, markerWidth, 2),
                Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, wrong ? ErrorColor : ActiveColor, 0, 0);
        }

        private float DrawLine(Rect bounds, string text, GUIStyle style)
        {
            textContent.text = text;
            style.fontSize = NormalFontSize;
            float width = style.CalcSize(textContent).x;
            if (width > bounds.width)
                style.fontSize = Mathf.Max(1, Mathf.FloorToInt(NormalFontSize * bounds.width / width));
            GUI.Label(bounds, textContent, style);
            return style.CalcSize(textContent).x;
        }

        private void CreateStyles(Font gameFont)
        {
            passage = new GUIStyle(GUI.skin.label)
            {
                font = gameFont, alignment = TextAnchor.MiddleCenter, fontSize = NormalFontSize,
                fontStyle = FontStyle.Normal, wordWrap = false, richText = true, padding = new RectOffset()
            };
            passage.normal.textColor = new Color32(243, 247, 252, 255);
            preview = new GUIStyle(passage) { richText = false };
            preview.normal.textColor = new Color32(243, 247, 252, 110);
        }
    }
}
