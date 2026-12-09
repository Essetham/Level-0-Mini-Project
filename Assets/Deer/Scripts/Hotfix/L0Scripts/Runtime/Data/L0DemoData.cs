using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo
{
    [Serializable]
    public class L0StoryDef
    {
        public string id;
        public string title;
        public string artKey;
    }

    [Serializable]
    public class L0UnitDef
    {
        public string id;
        public string title;
        public string description;
        public string posterKey;
        public string portraitKey;
        public string giftKey;
        public int requiredStars;
        public int maxStars = 10;
        public string status; // opened | preview | locked
        public L0StoryDef[] stories;
    }

    [Serializable]
    public class L0WorldDef
    {
        public int id;
        public int requiredStars;
        public string title;
        public string character;
        public string scene;
        public string description;
        public string colorHex;
        public string artKey;
        public int maxStars = 10;
        public float coverFocusY = 0.5f;
    }

    [Serializable]
    public class L0WordDef
    {
        public string id;
        public string zh;
        public string ipa;
        public string sheetKey;
        public int frameCount = 4;
        public int posterFrame;
        public int page;
    }

    [Serializable]
    public class L0GameDef
    {
        public string id;
        public string title;
        public string coverKey;
    }

    public static class L0Data
    {
        public const int CardsPerPage = 8;
        public const int TotalCards = 32;
        public const int AlbumPageCount = (TotalCards + CardsPerPage - 1) / CardsPerPage;
        public const int TotalStars = 200;
        public const int UnitCount = 20;
        public const int LessonsPerUnit = 3;

        private static readonly L0UnitDef[] FirstUnits =
        {
            new L0UnitDef
            {
                id = "luna", title = "Luna’s Warm Cocoon", description = "Wake up, Luna! Let’s play.",
                posterKey = "unit.luna.poster", portraitKey = "unit.luna.portrait", giftKey = "unit.luna.gift",
                requiredStars = 0, maxStars = 10, status = "opened",
                stories = new[]
                {
                    new L0StoryDef { id = "lesson1", title = "Luna, wake up!", artKey = "unit.luna.story.01" },
                    new L0StoryDef { id = "lesson2", title = "Luna, let’s play!", artKey = "unit.luna.story.02" },
                    new L0StoryDef { id = "story3", title = "Good night, Luna!", artKey = "unit.luna.story.03" },
                }
            },
            new L0UnitDef
            {
                id = "nia", title = "Sue’s New Classmates", description = "Come in. Meet new friends.",
                posterKey = "unit.nia.poster", giftKey = "unit.nia.gift",
                requiredStars = 3, maxStars = 10, status = "preview",
                stories = new[]
                {
                    new L0StoryDef { id = "lesson1", title = "Sue’s Classroom", artKey = "unit.nia.story.01" },
                    new L0StoryDef { id = "lesson2", title = "Who’s There?", artKey = "unit.nia.story.02" },
                    new L0StoryDef { id = "story3", title = "Let’s Play, Sue!", artKey = "unit.nia.story.03" },
                }
            },
            new L0UnitDef
            {
                id = "milo", title = "Bob’s Messy Kitchen", description = "Mix, cook, and share with Bob.",
                posterKey = "unit.milo.poster", giftKey = "ui.parcel.box",
                requiredStars = 8, maxStars = 10, status = "locked",
                stories = new[]
                {
                    new L0StoryDef { id = "lesson1", title = "Hello, Kitchen!", artKey = "unit.milo.story.01" },
                    new L0StoryDef { id = "lesson2", title = "Mix, Mix, Bob!", artKey = "unit.milo.story.02" },
                    new L0StoryDef { id = "story3", title = "Pancake Time!", artKey = "unit.milo.story.03" },
                }
            },
        };

        private static L0UnitDef[] _units;
        public static L0UnitDef[] Units => _units ??= BuildUnits();

        private static L0UnitDef[] BuildUnits()
        {
            var units = new L0UnitDef[UnitCount];
            Array.Copy(FirstUnits, units, FirstUnits.Length);
            for (int i = FirstUnits.Length; i < UnitCount; i++)
            {
                var w = Worlds[i];
                units[i] = new L0UnitDef
                {
                    id = "unit" + w.id.ToString("00"),
                    title = w.title, description = w.description,
                    posterKey = w.artKey, giftKey = "ui.parcel.box",
                    requiredStars = w.requiredStars, maxStars = 10, status = "locked",
                    stories = new[]
                    {
                        new L0StoryDef { id = "lesson1", title = w.character + "’s Story 1", artKey = w.artKey },
                        new L0StoryDef { id = "lesson2", title = w.character + "’s Story 2", artKey = w.artKey },
                        new L0StoryDef { id = "story3", title = w.character + "’s Story 3", artKey = w.artKey },
                    }
                };
            }
            return units;
        }

        public static bool IsUnitUnlocked(int unitIndex, L0DemoState state, L0DemoConfig config)
        {
            if (unitIndex < 0 || unitIndex >= Units.Length) return false;
            if (unitIndex == 0) return true;
            var unit = Units[unitIndex];
            if (config != null && config.IsUnitForceUnlocked(unitIndex)) return true;
            if (state != null)
            {
                if (state.parcelOpened != null && unitIndex < state.parcelOpened.Length && state.parcelOpened[unitIndex])
                    return true;
                if (state.totalStars >= unit.requiredStars) return true;
            }
            return unit.status == "opened" || unit.status == "preview";
        }

        public static int VisibleUnitCount(L0DemoState state, L0DemoConfig config)
        {
            int lastUnlocked = 0;
            for (int i = 0; i < Units.Length; i++)
                if (IsUnitUnlocked(i, state, config)) lastUnlocked = i;
            return Mathf.Min(Units.Length, lastUnlocked + 2);
        }

        public static readonly L0WorldDef[] Worlds =
        {
            W(1, 0, "Luna’s Warm Cocoon", "Luna", "Bedroom", "Wake up, Luna! Let’s play.", "#ead7aa"),
            W(2, 3, "Sue’s New Classmates", "Sue", "Classroom", "Come in. Meet new friends.", "#d4dbc1"),
            W(3, 8, "Bob’s Messy Kitchen", "Bob", "Kitchen", "Mix, flip, and make a little mess.", "#e9c59c", 0f),
            W(4, 12, "Terry’s Rainy Day", "Terry", "Rainy street", "Splash into a rainy-day adventure.", "#c9dce0", 0.37f),
            W(5, 16, "Daisy’s Garden Surprise", "Daisy", "Garden", "A tiny seed has a big surprise.", "#d0dfb5", 0.36f),
            W(6, 20, "Matt’s Market Morning", "Matt", "Market", "Find something fresh around every corner.", "#edc8ad", 0.08f),
            W(7, 30, "Nancy’s Beach Day", "Nancy", "Beach", "Build a castle by the sea.", "#c9e0dc"),
            W(8, 40, "Theo’s Tiny Train", "Theo", "Toy railway", "All aboard a very little train.", "#d2d6e6", 0.28f),
            W(9, 50, "Bella’s Forest Picnic", "Bella", "Forest", "Share a picnic with forest friends.", "#c5d7b4"),
            W(10, 60, "Ben’s Animal Helpers", "Ben", "Animal clinic", "A little care makes a big difference.", "#dbd5e6", 0.30f),
            W(11, 70, "Astrid’s Moonlight Camp", "Astrid", "Campsite", "Follow the fireflies to a cozy camp.", "#c3ccd9"),
            W(12, 80, "Leo’s Snowy Surprise", "Leo", "Snowy park", "Make a new friend in the snow.", "#d5e7e9"),
            W(13, 90, "Liz’s Little Workshop", "Liz", "Workshop", "Small hands can make wonderful things.", "#dfc5ac", 0.20f),
            W(14, 100, "Tommy’s Friendly Farm", "Tommy", "Farm", "Meet the animals and lend a hand.", "#d3dab5", 0.30f),
            W(15, 110, "Joy’s Underwater Friends", "Joy", "Coral reef", "Dive into a world of little wonders.", "#bcded9", 0.26f),
            W(16, 120, "Max’s Music Parade", "Max", "Parade", "March along and make some music.", "#ecc8b3"),
            W(17, 130, "Skylar’s Cloud Adventure", "Skylar", "Cloud sky", "Float up to a sky full of surprises.", "#d9d8e9"),
            W(18, 140, "Alex’s Dinosaur Trail", "Alex", "Dinosaur valley", "Follow the footprints to a giant friend.", "#c7d5af", 0.18f),
            W(19, 150, "Zoe’s Starship Sleepover", "Zoe", "Starship", "A cozy sleepover among the stars.", "#ccd0e1"),
            W(20, 160, "Kevin’s Festival of Lights", "Kevin", "Lantern garden", "Bring a little light to every friend.", "#e5ca9c", 0.37f),
        };

        public static readonly L0WordDef[] Words = BuildWords();

        public static readonly L0GameDef[] Games =
        {
            G("game1", "Listen & Pop", "cover.game1"),
            G("game2", "Teddy’s Room", "cover.game2"),
            G("game3", "Dessert Shop", "cover.game3"),
            G("game4", "Magic Moves", "cover.game4"),
        };

        static L0WorldDef W(int id, int stars, string title, string character, string scene, string desc, string color, float coverFocusY = 0.5f)
            => new L0WorldDef
            {
                id = id, requiredStars = stars, title = title, character = character, scene = scene,
                description = desc, colorHex = color, artKey = $"world.{id:00}", coverFocusY = coverFocusY
            };

        static L0GameDef G(string id, string title, string cover) => new L0GameDef { id = id, title = title, coverKey = cover };

        static L0WordDef[] BuildWords()
        {
            var raw = new (string id, string zh, string ipa)[]
            {
                ("open","打开","/ˈoʊpən/"),("close","关上","/kloʊz/"),("listen","听","/ˈlɪsən/"),
                ("run","跑","/rʌn/"),("ball","球","/bɔːl/"),("cat","猫","/kæt/"),
                ("book","书","/bʊk/"),("sleep","睡觉","/sliːp/"),("bear","熊","/ber/"),
                ("walk","走","/wɔːk/"),("round","圆的","/raʊnd/"),("in","在里面","/ɪn/"),
                ("bird","鸟","/bɝːd/"),("sit","坐下","/sɪt/"),("stand","站起来","/stænd/"),
                ("out","出来","/aʊt/"),("sun","太阳","/sʌn/"),("wake-up","起床啦！","/weɪk ʌp/"),
                ("good-night","晚安！","/ɡʊd naɪt/"),("big","大","/bɪɡ/"),
                ("small","小","/smɔːl/"),("soft","软的","/sɔːft/"),
                ("on","在上面","/ɑːn/"),("under","在下面","/ˈʌndər/"),
                ("play","玩","/pleɪ/"),("happy","开心","/ˈhæpi/"),("up","向上","/ʌp/"),
                ("down","向下","/daʊn/"),("slow","慢","/sloʊ/"),("fast","快","/fæst/"),
                ("turn","转","/tɜːrn/"),("stop","停","/stɑːp/"),
            };
            var list = new L0WordDef[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                list[i] = new L0WordDef
                {
                    id = raw[i].id, zh = raw[i].zh, ipa = raw[i].ipa,
                    sheetKey = $"word.{raw[i].id}", frameCount = 4, posterFrame = 0,
                    page = i / CardsPerPage
                };
            }
            return list;
        }

        public static L0UnitDef Unit(string id)
        {
            foreach (var u in Units) if (u.id == id) return u;
            return Units[0];
        }

        public static L0WordDef Word(string id)
        {
            foreach (var w in Words) if (w.id == id) return w;
            return null;
        }
    }

    public static class L0Colors
    {
        public static readonly Color Ink = Hex("#30483d");
        public static readonly Color InkSoft = Hex("#35584b");
        public static readonly Color Muted = Hex("#64735f");
        public static readonly Color Green = Hex("#4d653e");
        public static readonly Color GreenButton = Hex("#7a9467");
        public static readonly Color Gold = Hex("#b28736");
        public static readonly Color GoldBright = Hex("#deb14e");
        public static readonly Color Paper = Hex("#fffbed");
        public static readonly Color PaperWarm = Hex("#fff7e6");
        public static readonly Color SceneBg = Hex("#f5eedb");
        public static readonly Color Overlay = new Color(35f / 255f, 48f / 255f, 34f / 255f, 0.8f);
        public static readonly Color White = Color.white;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
