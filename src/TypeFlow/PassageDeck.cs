using System;
using System.Collections.Generic;

namespace TypeFlow
{
    internal sealed class PassageDeck
    {
        private readonly string[] passages;
        private readonly Random random;
        private int index;
        private string lastPassage;

        public PassageDeck(string library, Random random)
        {
            passages = library.Replace("\r\n", "\n").TrimEnd('\n')
                .Split(new[] { "\n\n" }, StringSplitOptions.None);
            if (passages.Length < 2)
                throw new ArgumentException("At least two passages are required.", nameof(library));
            this.random = random;
            index = passages.Length;

            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string passage in passages)
            {
                var sequence = new BeatSequence(passage);
                if (!unique.Add(sequence.Passage))
                    throw new ArgumentException("Duplicate passage.", nameof(library));
                if (BeatCount == 0)
                    BeatCount = sequence.Passage.Length;
                else if (sequence.Passage.Length != BeatCount)
                    throw new ArgumentException("All passages must have the same number of beats.", nameof(library));
            }
        }

        public int BeatCount { get; }

        public BeatSequence Draw()
        {
            if (index == passages.Length)
            {
                for (int end = passages.Length - 1; end > 0; end--)
                {
                    int other = random.Next(end + 1);
                    (passages[end], passages[other]) = (passages[other], passages[end]);
                }
                if (passages[0] == lastPassage)
                {
                    int other = random.Next(1, passages.Length);
                    (passages[0], passages[other]) = (passages[other], passages[0]);
                }
                index = 0;
            }

            lastPassage = passages[index++];
            return new BeatSequence(lastPassage);
        }
    }
}
