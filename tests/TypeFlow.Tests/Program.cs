using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TypeFlow;

void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}

var sequence = new BeatSequence("go 3");
Equal<char?>('g', sequence.Next);
Equal(false, sequence.CheckKey('o'));
Equal(0, sequence.Position);
Equal<char?>('o', sequence.LastWrongKey);
Equal(true, sequence.CheckKey('g'));
Equal(0, sequence.Position);
Equal(false, sequence.RecordNativeHit(0, 0, false));
Equal<char?>('g', sequence.Next);
Equal(true, sequence.RecordNativeHit(0, 1, true));
Equal<char?>(null, sequence.LastWrongKey);
Equal(false, sequence.RecordNativeHit(0, 1, true));
Equal(1, sequence.Position);
Equal(false, sequence.RecordNativeHit(1, 3, true));
Equal(1, sequence.Position);

foreach (char expected in "o 3")
{
    Equal(true, sequence.CheckKey(expected));
    Equal(true, sequence.RecordNativeHit(sequence.Position, sequence.Position + 1, true));
}
Equal(true, sequence.Complete);
Equal(false, sequence.CheckKey('a'));
Equal(false, sequence.RecordNativeHit(4, 5, true));

var retry = new BeatSequence(sequence.Passage);
Equal(0, retry.Position);
Equal(false, retry.CheckKey('\u4e2d'));
Equal<char?>(null, retry.LastWrongKey);

var sentences = new BeatSequence("go 35\nnow\nthen");
Equal("go 35nowthen", sentences.Passage);
Equal((0, 5, 8), sentences.Sentences);
foreach (char key in "go 3")
{
    Equal(true, sentences.CheckKey(key));
    Equal(true, sentences.RecordNativeHit(sentences.Position, sentences.Position + 1, true));
    Equal((0, 5, 8), sentences.Sentences);
}
Equal(false, sentences.CheckKey(','));
Equal(false, sentences.CheckKey('.'));
Equal<char?>('5', sentences.Next);
Equal(true, sentences.RecordNativeHit(4, 5, true));
Equal<char?>('n', sentences.Next);
Equal((5, 8, 12), sentences.Sentences);
foreach (char key in "now")
{
    Equal(true, sentences.CheckKey(key));
    Equal(true, sentences.RecordNativeHit(sentences.Position, sentences.Position + 1, true));
}
Equal((8, 12, 12), sentences.Sentences);

using var chart = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "main.adofai")));
string library = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "passages.txt"));
var deck = new PassageDeck(library, new Random(84));
Equal(88, deck.BeatCount);
Equal(deck.BeatCount + 1, chart.RootElement.GetProperty("angleData").GetArrayLength());
Equal("pulse.ogg", chart.RootElement.GetProperty("settings").GetProperty("songFilename").GetString());
var seen = new HashSet<string>();
string last = null;
for (int index = 0; index < 50; index++)
{
    BeatSequence demo = deck.Draw();
    last = demo.Passage;
    Equal(true, seen.Add(last));
    Equal(0, demo.Position);
    Equal(88, demo.Passage.Length);
    Equal(true, demo.Sentences.End < demo.Sentences.PreviewEnd);
    foreach (char expected in demo.Passage)
    {
        Equal(true, expected == ' ' || expected is >= 'a' and <= 'z');
        Equal(true, demo.CheckKey(expected));
        Equal(true, demo.RecordNativeHit(demo.Position, demo.Position + 1, true));
    }
    Equal(true, demo.Complete);
}
var reshuffled = deck.Draw();
Equal(true, seen.Contains(reshuffled.Passage));
Equal(false, reshuffled.Passage == last);
Console.WriteLine("TypeFlow checks passed for 50 unique passages, matching chart length, sentence boundaries, shuffle cycles, and native hit rules.");
