namespace Pharaoh.Core
{
    public enum Level { Easy, Normal, Hard }

    /// <summary>What a level changes. The puzzles themselves are the same in all three.</summary>
    public sealed class LevelRules
    {
        /// <summary>A mistake does not undo what was already right.</summary>
        public bool KeepsProgress { get; private set; }

        /// <summary>The shining light always shows the way to the next puzzle, without asking.</summary>
        public bool LightLeads { get; private set; }

        /// <summary>Somebody who is stuck gets the next hint by itself instead of an offer.</summary>
        public bool HintsComeAlone { get; private set; }

        public bool OffersHelp { get; private set; }

        /// <summary>The last hint is the answer.</summary>
        public bool GivesAnswer { get; private set; }

        public float Patience { get; private set; }
        public int MistakeLimit { get; private set; }

        public static LevelRules For(Level level) => level switch
        {
            Level.Easy => new LevelRules { KeepsProgress = true, LightLeads = true, HintsComeAlone = true, OffersHelp = true, GivesAnswer = true, Patience = 25f, MistakeLimit = 2 },
            Level.Normal => new LevelRules { OffersHelp = true, GivesAnswer = true, Patience = StuckWatch.DefaultPatience, MistakeLimit = StuckWatch.DefaultMistakeLimit },
            _ => new LevelRules { Patience = StuckWatch.DefaultPatience, MistakeLimit = StuckWatch.DefaultMistakeLimit }
        };
    }
}
