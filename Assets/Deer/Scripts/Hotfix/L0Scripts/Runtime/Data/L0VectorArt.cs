using UnityEngine;

namespace L0Demo
{
    public static class L0VectorArt
    {
        public static Sprite Resolve(string key)
        {
            var map = L0DemoContext.Current != null ? L0DemoContext.Current.Art : L0ArtMap.Active;
            return map != null ? map.Resolve(key) : null;
        }

        public static Sprite Word(string id) => Resolve("vec.word." + id);
        public static Sprite Toy(string id) => Resolve("vec.toy." + id);
        public static Sprite Cover(int game) => Resolve("vec.cover.game" + (game + 1));
        public static Sprite Cover(string name) => Resolve("vec.cover." + name);
        public static Sprite Room(string name) => Resolve("vec.room." + name);
        public static Sprite Icon(string name) => Resolve("vec.icon." + name);
        public static Sprite Ui(string name) => Resolve("vec.ui." + name);
    }
}
