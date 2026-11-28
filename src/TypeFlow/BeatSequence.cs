using System;

namespace TypeFlow
{
    internal sealed class BeatSequence
    {
        private readonly int[] sentenceEnds;
        private int sentenceIndex;

        public BeatSequence(string passage)
        {
            if (string.IsNullOrWhiteSpace(passage))
                throw new ArgumentException("The chart needs an English passage.", nameof(passage));
            string[] sentences = passage.Split('\n');
            sentenceEnds = new int[sentences.Length];
            int end = 0;
            for (int index = 0; index < sentences.Length; index++)
            {
                string sentence = sentences[index];
                if (sentence.Length == 0 || sentence[0] == ' ' || sentence[sentence.Length - 1] == ' ')
                    throw new ArgumentException("A sentence must start and end with a letter or digit.", nameof(passage));
                foreach (char character in sentence)
                    if (!IsPlayable(character))
                        throw new ArgumentException("Use lowercase English letters, digits, and spaces.", nameof(passage));
                end += sentence.Length;
                sentenceEnds[index] = end;
            }
            Passage = string.Concat(sentences);
        }

        public string Passage { get; }
        public int Position { get; private set; }
        public (int Start, int End, int PreviewEnd) Sentences =>
            (sentenceIndex == 0 ? 0 : sentenceEnds[sentenceIndex - 1],
                sentenceEnds[sentenceIndex],
                sentenceEnds[Math.Min(sentenceIndex + 1, sentenceEnds.Length - 1)]);
        public char? LastWrongKey { get; private set; }
        public char? Next => Position == Passage.Length ? (char?)null : Passage[Position];
        public bool Complete => !Next.HasValue;

        public bool CheckKey(char key)
        {
            if (Complete || !IsPlayable(key))
                return false;
            if (key == Next)
                return true;
            LastWrongKey = key;
            return false;
        }

        public bool RecordNativeHit(int fromFloor, int toFloor, bool succeeded)
        {
            return succeeded && fromFloor == Position && toFloor == fromFloor + 1 && Advance();
        }

        public bool Advance()
        {
            if (Complete)
                return false;
            Position++;
            LastWrongKey = null;
            if (!Complete && Position == sentenceEnds[sentenceIndex])
                sentenceIndex++;
            return true;
        }

        private static bool IsPlayable(char character) =>
            (character >= 'a' && character <= 'z') ||
            (character >= '0' && character <= '9') ||
            character == ' ';
    }
}
