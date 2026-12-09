namespace L0Demo
{
    public class L0GameInfo
    {
        public string id;
        public string title;
        public string subtitle;
        public string subtitleEn;
        public string coverKey;
        public int practiceTotal;
        public string[] words;
    }

    public static class L0ArcadeData
    {
        public static readonly string[] ListenWords = { "sun", "bear", "bird", "ball", "book", "cat" };
        public static readonly string[] PlaceWords = { "in", "out", "on", "under" };
        public static readonly string[] PlaceToys = { "bear", "cat", "dog", "bird" };
        public static readonly string[] DessertWords = { "open", "close", "up", "down", "big", "small" };
        public static readonly string[] DessertGuests = { "rabbit", "fox", "giraffe", "turtle", "bear", "mouse" };
        public static readonly string[] MagicActions = { "walk", "run", "stop", "sit", "stand", "open", "close" };
        public static readonly string[] SequenceActions = { "walk", "run", "stop" };

        public static readonly string[][] PairBoards =
        {
            new[] { "big", "small", "open", "close", "up", "down" },
            new[] { "sit", "stand", "slow", "fast", "in", "out" }
        };

        public static readonly string[][] SequencePractice =
        {
            new[] { "walk", "stop" },
            new[] { "run", "walk" },
            new[] { "walk", "run", "stop" },
            new[] { "run", "stop", "walk" }
        };

        public static readonly L0GameInfo[] Games =
        {
            new L0GameInfo
            {
                id = "game1", title = "Listen & Pop", subtitle = "听一听，戳破正确的气球", subtitleEn = "Listen and pop the right balloon",
                coverKey = "vec.cover.game1", practiceTotal = 6, words = ListenWords
            },
            new L0GameInfo
            {
                id = "game2", title = "Teddy's Room", subtitle = "听单词，把小熊放进正确的房间位置", subtitleEn = "Listen and place the toy in the room",
                coverKey = "vec.cover.game2", practiceTotal = 4, words = PlaceWords
            },
            new L0GameInfo
            {
                id = "game3", title = "Dessert Shop", subtitle = "听一听，为客人准备甜点", subtitleEn = "Listen and serve the right dessert",
                coverKey = "vec.cover.game3", practiceTotal = 6, words = DessertWords
            },
            new L0GameInfo
            {
                id = "game4", title = "Magic Moves", subtitle = "跟随魔术师，记住并表演动作", subtitleEn = "Follow the magician and repeat the moves",
                coverKey = "vec.cover.game4", practiceTotal = 7, words = MagicActions
            }
        };

        public static L0GameInfo Get(int index) => Games[index < 0 || index >= Games.Length ? 0 : index];

        public static string[] PairPartners(int board, string word)
        {
            if (board < 0 || board >= PairBoards.Length) return new string[0];
            var list = PairBoards[board];
            for (int i = 0; i < list.Length; i += 2)
            {
                if (list[i] == word) return new[] { list[i], list[i + 1] };
                if (list[i + 1] == word) return new[] { list[i], list[i + 1] };
            }
            return new string[0];
        }
    }

    public static class L0ArcadeRules
    {
        public static int DessertPoints(int priorStreak) => 10 + System.Math.Min(10, 2 * System.Math.Max(0, priorStreak));
        public static int DessertPairStart(int order) => order & ~1;
        public static int DessertResponseSeconds(int current, bool hit) => System.Math.Max(1, System.Math.Min(6, current + (hit ? -1 : 1)));
        public static int DessertPhase(float elapsed) => elapsed >= 30f ? 2 : elapsed >= 15f ? 1 : 0;
        public static int TeddyPhase(int placement) => placement < 4 ? 0 : placement < 8 ? 1 : 2;
        public static float TeddySeconds(int placement) => TeddyPhase(placement) == 0 ? 7f : TeddyPhase(placement) == 1 ? 5f : 3f;
        public static bool TeddyMirrored(int placement) => TeddyPhase(placement) == 2;
        public static int MagicAct(int round) => round < 4 ? 0 : round < 8 ? 1 : 2;
    }
}
