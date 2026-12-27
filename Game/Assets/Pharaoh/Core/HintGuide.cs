using System;
using System.Collections.Generic;

namespace Pharaoh.Core
{
    /// <summary>
    /// Hints for one puzzle, from a push in the right direction to the answer.
    /// The explorer always decides how far to go.
    /// </summary>
    public sealed class HintLadder
    {
        private readonly IReadOnlyList<string> _hints;
        private readonly Func<string> _answer;

        public HintLadder(IReadOnlyList<string> hints, Func<string> answer) => (_hints, _answer) = (hints, answer);

        public int Given { get; private set; }
        public int Total => _hints.Count + (GivesAnswer ? 1 : 0);

        /// <summary>Without it the ladder ends one step before the answer.</summary>
        public bool GivesAnswer { get; set; } = true;

        /// <summary>The next hint. After the last one it keeps giving the answer, which may change with the puzzle.</summary>
        public string Next()
        {
            string text = Given < _hints.Count ? _hints[Given] : GivesAnswer ? _answer() : _hints[^1];
            Given = Math.Min(Given + 1, Total);
            return text;
        }
    }

    /// <summary>Notices when somebody is stuck: no progress for a while, or several mistakes in a row.</summary>
    public sealed class StuckWatch
    {
        public const float DefaultPatience = 55f;
        public const int DefaultMistakeLimit = 3;

        public float Patience { get; set; } = DefaultPatience;
        public int MistakeLimit { get; set; } = DefaultMistakeLimit;

        private float _idle;
        private int _mistakes;

        public void Progress() => (_idle, _mistakes) = (0f, 0);
        public void Mistake() => _mistakes++;

        /// <summary>True once each time help should be offered.</summary>
        public bool Tick(float seconds)
        {
            _idle += seconds;
            if (_idle < Patience && _mistakes < MistakeLimit) return false;
            Progress();
            return true;
        }
    }

    /// <summary>Clues the explorer has found, each written down once.</summary>
    public sealed class Notebook
    {
        private readonly List<string> _notes = new();

        public IReadOnlyList<string> Notes => _notes;

        public bool Write(string note)
        {
            if (_notes.Contains(note)) return false;
            _notes.Add(note);
            return true;
        }
    }
}
