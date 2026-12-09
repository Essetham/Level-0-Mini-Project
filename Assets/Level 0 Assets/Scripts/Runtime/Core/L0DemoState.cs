using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo
{
    public enum L0Screen
    {
        Library = 0,
        Book = 1,
        StarLibrary = 2,
        Pouch = 3,
        Album = 4,
        Arcade = 5
    }

    [Serializable]
    public class L0ArcadeV132Record
    {
        public int practiceOrdinal;
        public bool completed;
        public int attempts;
        public bool hasScore;
        public int bestScore;
    }

    [Serializable]
    public class L0DemoState
    {
        public int selectedUnitIndex;
        public int totalStars = 3;
        public int[] unitStars = DefaultUnitStars();
        public bool[] parcelOpened = DefaultParcelOpened();
        public bool[] previewOnly = DefaultPreviewOnly();
        public bool[] storyDone = new bool[L0Data.UnitCount * L0Data.LessonsPerUnit];
        public List<string> collectedWords = new List<string>();
        public List<string> placedWords = new List<string>();
        public int albumPage;
        public bool soundMuted = true;
        public bool musicEnabled = false;
        public int screen = (int)L0Screen.Library;
        public int selectedGame;
        public int[] gameStars = new int[4];
        public int[] gamePracticeCount = new int[4];
        public float[] gameBestSeconds = { -1f, -1f, -1f, -1f };
        public int[] gameAttempts = new int[4];
        public L0ArcadeV132Record[] arcadeV132;
        public string language = "zh";

        public string NormalizedLanguage() => language == "en" ? "en" : "zh";
        public bool IsEnglish => NormalizedLanguage() == "en";
        public bool IsBilingual => !IsEnglish;

        private L0ArcadeV132Record NewRulesRecord(int game)
        {
            if (game < 2 || game > 3) return null;
            if (arcadeV132 == null || arcadeV132.Length != 2)
            {
                var records = new L0ArcadeV132Record[2];
                if (arcadeV132 != null)
                    Array.Copy(arcadeV132, records, Math.Min(arcadeV132.Length, records.Length));
                arcadeV132 = records;
            }
            int index = game - 2;
            if (arcadeV132[index] == null) arcadeV132[index] = new L0ArcadeV132Record();
            return arcadeV132[index];
        }

        public bool IsStoryDone(int unit, int story)
        {
            int index = unit * L0Data.LessonsPerUnit + story;
            return storyDone != null && unit >= 0 && unit < L0Data.UnitCount && story >= 0 && story < L0Data.LessonsPerUnit
                && index < storyDone.Length && storyDone[index];
        }

        public void SetStoryDone(int unit, int story, bool value)
        {
            if (unit < 0 || unit >= L0Data.UnitCount || story < 0 || story >= L0Data.LessonsPerUnit) return;
            int size = L0Data.UnitCount * L0Data.LessonsPerUnit;
            if (storyDone == null || storyDone.Length < size) Array.Resize(ref storyDone, size);
            storyDone[unit * L0Data.LessonsPerUnit + story] = value;
        }

        public static int[] DefaultUnitStars()
        {
            var stars = new int[L0Data.UnitCount];
            stars[0] = 3;
            return stars;
        }

        public static bool[] DefaultParcelOpened()
        {
            var opened = new bool[L0Data.UnitCount];
            opened[0] = true;
            opened[1] = true;
            return opened;
        }

        public static bool[] DefaultPreviewOnly()
        {
            var preview = new bool[L0Data.UnitCount];
            for (int i = 1; i < preview.Length; i++) preview[i] = true;
            return preview;
        }

        public int UnitStars(int unit) => unitStars != null && unit >= 0 && unit < unitStars.Length ? unitStars[unit] : 0;

        public bool OwnsWord(string id) => collectedWords != null && collectedWords.Contains(id);
        public bool PlacedWord(string id) => placedWords != null && placedWords.Contains(id);

        public int ActiveCollectedWordCount()
        {
            int count = 0;
            foreach (var word in L0Data.Words)
                if (OwnsWord(word.id)) count++;
            return count;
        }

        public int ActiveUnplacedWordCount()
        {
            int count = 0;
            foreach (var word in L0Data.Words)
                if (OwnsWord(word.id) && !PlacedWord(word.id)) count++;
            return count;
        }

        public bool GameRewardGranted(int game) => gameStars != null && game >= 0 && game < gameStars.Length && gameStars[game] > 0;
        public int GameStars(int game)
        {
            var record = NewRulesRecord(game);
            return record != null ? (record.completed ? 1 : 0) : (GameRewardGranted(game) ? 1 : 0);
        }

        public void SetGameStars(int game, int stars)
        {
            if (gameStars == null || gameStars.Length != 4) gameStars = new int[4];
            if (game < 0 || game >= 4) return;
            var record = NewRulesRecord(game);
            if (record != null) record.completed = stars > 0;
            if (stars > 0) gameStars[game] = 1;
            else if (record == null) gameStars[game] = 0;
        }

        public bool AwardGameChallenge(int game)
        {
            if (game < 0 || game >= 4) return false;
            bool first = !GameRewardGranted(game);
            SetGameStars(game, 1);
            if (!first) return false;
            if (unitStars == null || unitStars.Length < L0Data.UnitCount) Array.Resize(ref unitStars, L0Data.UnitCount);
            unitStars[0] = Mathf.Min(10, unitStars[0] + 1);
            totalStars++;
            return true;
        }

        public int GamePracticeCount(int game)
        {
            var record = NewRulesRecord(game);
            return record != null ? record.practiceOrdinal :
                (gamePracticeCount != null && game >= 0 && game < gamePracticeCount.Length ? gamePracticeCount[game] : 0);
        }

        public void SetGamePracticeCount(int game, int count)
        {
            if (game < 0 || game >= 4) return;
            var record = NewRulesRecord(game);
            if (record != null) record.practiceOrdinal = Mathf.Max(record.practiceOrdinal, Mathf.Clamp(count, 0, 99));
            else
            {
                if (gamePracticeCount == null || gamePracticeCount.Length != 4) gamePracticeCount = new int[4];
                gamePracticeCount[game] = Mathf.Max(gamePracticeCount[game], Mathf.Clamp(count, 0, 99));
            }
        }

        public float GameBestSeconds(int game) => game >= 0 && game < 2 && gameBestSeconds != null && game < gameBestSeconds.Length ? gameBestSeconds[game] : -1f;

        public void SetGameBest(int game, float seconds)
        {
            if (gameBestSeconds == null || gameBestSeconds.Length != 4) gameBestSeconds = new float[4];
            if (game < 0 || game >= 2) return;
            var current = gameBestSeconds[game];
            if (current < 0f || seconds < current) gameBestSeconds[game] = seconds;
        }

        public int GameBestScore(int game)
        {
            var record = NewRulesRecord(game);
            return game == 2 && record != null && record.hasScore ? record.bestScore : -1;
        }

        public void SetGameBestScore(int game, int score)
        {
            var record = NewRulesRecord(game);
            if (game != 2 || record == null) return;
            if (!record.hasScore || score > record.bestScore) record.bestScore = Mathf.Max(0, score);
            record.hasScore = true;
        }

        public int GameAttempts(int game)
        {
            var record = NewRulesRecord(game);
            return record != null ? record.attempts :
                (gameAttempts != null && game >= 0 && game < gameAttempts.Length ? gameAttempts[game] : 0);
        }

        public void AddGameAttempt(int game)
        {
            if (game < 0 || game >= 4) return;
            var record = NewRulesRecord(game);
            if (record != null) record.attempts++;
            else
            {
                if (gameAttempts == null || gameAttempts.Length != 4) gameAttempts = new int[4];
                gameAttempts[game]++;
            }
        }
    }

    public static class L0SaveService
    {
        public const string Key = "l0demo.state.v1";
#if UNITY_EDITOR
        public const string PreviewSessionKey = "L0.ParityPreview.Active";
        public const string RebakeSessionKey = "L0.RebakePrefabs.Active";
#endif

        public static bool IsPreview
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool(PreviewSessionKey, false) ||
                       UnityEditor.SessionState.GetBool(RebakeSessionKey, false);
#else
                return false;
#endif
            }
        }

        public static bool IsRebake
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool(RebakeSessionKey, false);
#else
                return false;
#endif
            }
        }

        public static L0DemoState Load()
        {
            if (IsPreview) return CreateSeed();
            var json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return CreateSeed();
            try
            {
                var state = JsonUtility.FromJson<L0DemoState>(json);
                if (state == null) return CreateSeed();
                Normalize(state);
                return state;
            }
            catch
            {
                return CreateSeed();
            }
        }

        public static void Save(L0DemoState state)
        {
            if (state == null || IsPreview) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            if (IsPreview) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static L0DemoState CreateSeed()
        {
            var s = new L0DemoState
            {
                selectedUnitIndex = 0,
                totalStars = 3,
                unitStars = L0DemoState.DefaultUnitStars(),
                parcelOpened = L0DemoState.DefaultParcelOpened(),
                previewOnly = L0DemoState.DefaultPreviewOnly(),
                storyDone = new bool[L0Data.UnitCount * L0Data.LessonsPerUnit],
                albumPage = 0,
                soundMuted = false,
                musicEnabled = false,
                screen = (int)L0Screen.Library,
                gameStars = new int[4],
                gamePracticeCount = new int[4],
                gameBestSeconds = new[] { -1f, -1f, -1f, -1f },
                gameAttempts = new int[4],
                language = "zh"
            };
            s.storyDone[0] = true;
            s.storyDone[1] = true;
            s.storyDone[2] = true;
            return s;
        }

        private static T[] ResizeCopy<T>(T[] source, int size, T fill)
        {
            var result = new T[size];
            for (int i = 0; i < size; i++)
                result[i] = source != null && i < source.Length ? source[i] : fill;
            return result;
        }

        public static void Normalize(L0DemoState s)
        {
            s.language = s.NormalizedLanguage();
            int storySize = L0Data.UnitCount * L0Data.LessonsPerUnit;
            s.unitStars = s.unitStars == null || s.unitStars.Length == 0 ? L0DemoState.DefaultUnitStars() : ResizeCopy(s.unitStars, L0Data.UnitCount, 0);
            s.parcelOpened = s.parcelOpened == null || s.parcelOpened.Length == 0 ? L0DemoState.DefaultParcelOpened() : ResizeCopy(s.parcelOpened, L0Data.UnitCount, false);
            s.previewOnly = s.previewOnly == null || s.previewOnly.Length == 0 ? L0DemoState.DefaultPreviewOnly() : ResizeCopy(s.previewOnly, L0Data.UnitCount, true);
            s.storyDone = ResizeCopy(s.storyDone, storySize, false);
            if (s.collectedWords == null) s.collectedWords = new List<string>();
            if (s.placedWords == null) s.placedWords = new List<string>();
            if (s.gameStars == null || s.gameStars.Length != 4) s.gameStars = new int[4];
            if (s.gamePracticeCount == null || s.gamePracticeCount.Length != 4) s.gamePracticeCount = new int[4];
            if (s.gameBestSeconds == null || s.gameBestSeconds.Length != 4) s.gameBestSeconds = new[] { -1f, -1f, -1f, -1f };
            if (s.gameAttempts == null || s.gameAttempts.Length != 4) s.gameAttempts = new int[4];
            s.selectedUnitIndex = Mathf.Clamp(s.selectedUnitIndex, 0, L0Data.UnitCount - 1);
            s.selectedGame = Mathf.Clamp(s.selectedGame, 0, 3);
            s.albumPage = Mathf.Clamp(s.albumPage, 0, L0Data.AlbumPageCount - 1);
        }
    }
}
