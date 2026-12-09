using System;
using System.Collections.Generic;

namespace L0Demo
{
    public sealed class L0MagicRound
    {
        public int act;
        public string[] spoken;
        public string[] setUp;
        public string[] removed;
    }

    public static class L0MagicRoundFactory
    {
        private static readonly string[] Actions = { "walk", "run", "stop", "sit", "stand", "open", "close" };
        private static readonly string[] Moving = { "walk", "run" };
        private static readonly string[] FirstAct = { "walk", "run", "stop" };
        private static readonly string[] FromStand = { "walk", "run", "sit" };
        private static readonly string[] FromWalk = { "run", "stop", "sit" };
        private static readonly string[] FromRun = { "walk", "stop", "sit" };
        private static readonly string[] FromSit = { "stand" };

        public static L0MagicRound[][] Create(Func<double> random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var twoOpen = WithProps(2, new[] { "open" });
            var threeOpen = WithProps(3, new[] { "open" });
            var threeBoth = WithProps(3, new[] { "open", "close" });
            var threeMoves = Movements(3, "stand");
            var fourBoth = WithProps(4, new[] { "open", "close" });
            var five = new List<string[]>();
            foreach (var item in fourBoth) five.Add(Append(item, "open"));
            foreach (var item in Movements(4, "stand"))
                if (new HashSet<string>(item).Count < item.Length) five.Add(Append(item, "open"));

            string initial = Pick(Moving, random);
            var first = Shuffle(new[]
            {
                Round(1, new[] { "walk" }),
                Round(1, new[] { "run" }),
                Round(1, new[] { "stop" }, new[] { initial })
            }, random);
            string extra = Pick(FirstAct, random);
            int original = first.FindIndex(round => round.spoken[0] == extra);
            var slots = new List<int>();
            for (int i = 0; i < 4; i++) if (i != original && i != original + 1) slots.Add(i);
            string setup = Moving[0] != (extra == "stop" ? initial : extra) ? Moving[0] : Moving[1];
            first.Insert(Pick(slots, random), Round(1, new[] { extra }, new[] { setup }));

            string[] secondFirst = Pick(twoOpen, random);
            string other = Array.Find(secondFirst, word => word != "open");
            var candidates = twoOpen.FindAll(words => Array.IndexOf(words, other) < 0);
            string[] secondSecond = Pick(candidates, random);
            var secondTail = Shuffle(new[] { Pick(threeOpen, random), Pick(threeBoth, random) }, random);
            var second = new[]
            {
                Round(2, secondFirst), Round(2, secondSecond),
                Round(2, secondTail[0]), Round(2, secondTail[1])
            };

            string[] fourth = Pick(fourBoth, random);
            var finalCandidates = five.FindAll(words => DifferentPrefix(words, fourth));
            string[] fifth = Pick(finalCandidates, random);
            var thirdWords = new[] { Pick(threeMoves, random), fourth, fifth };
            var third = new L0MagicRound[thirdWords.Length];
            for (int i = 0; i < third.Length; i++)
                third[i] = Round(3, thirdWords[i], null, Shuffle(Actions, random).ToArray());
            return new[] { first.ToArray(), second, third };
        }

        private static L0MagicRound Round(int act, string[] spoken, string[] setup = null, string[] removed = null)
        {
            return new L0MagicRound
            {
                act = act,
                spoken = (string[])spoken.Clone(),
                setUp = setup != null ? (string[])setup.Clone() : Array.Empty<string>(),
                removed = removed != null ? (string[])removed.Clone() : Array.Empty<string>()
            };
        }

        private static bool DifferentPrefix(string[] words, string[] prefix)
        {
            for (int i = 0; i < prefix.Length; i++) if (words[i] != prefix[i]) return true;
            return false;
        }

        private static string[] Append(string[] values, string last)
        {
            var result = new string[values.Length + 1];
            Array.Copy(values, result, values.Length);
            result[values.Length] = last;
            return result;
        }

        private static List<string[]> Movements(int length, string previous)
        {
            var result = new List<string[]>();
            if (length == 0) { result.Add(Array.Empty<string>()); return result; }
            string[] next = previous == "walk" ? FromWalk : previous == "run" ? FromRun :
                previous == "sit" ? FromSit : FromStand;
            foreach (var action in next)
                foreach (var rest in Movements(length - 1, action))
                    result.Add(Prepend(action, rest));
            return result;
        }

        private static List<string[]> WithProps(int length, string[] props)
        {
            var result = new List<string[]>();
            foreach (var movement in Movements(length - props.Length, "stand"))
                result.AddRange(Interleave(movement, 0, props, 0));
            return result;
        }

        private static List<string[]> Interleave(string[] first, int left, string[] second, int right)
        {
            var result = new List<string[]>();
            if (left == first.Length)
            {
                var rest = new string[second.Length - right];
                Array.Copy(second, right, rest, 0, rest.Length);
                result.Add(rest);
            }
            else if (right == second.Length)
            {
                var rest = new string[first.Length - left];
                Array.Copy(first, left, rest, 0, rest.Length);
                result.Add(rest);
            }
            else
            {
                foreach (var rest in Interleave(first, left + 1, second, right))
                    result.Add(Prepend(first[left], rest));
                foreach (var rest in Interleave(first, left, second, right + 1))
                    result.Add(Prepend(second[right], rest));
            }
            return result;
        }

        private static string[] Prepend(string first, string[] rest)
        {
            var result = new string[rest.Length + 1];
            result[0] = first;
            Array.Copy(rest, 0, result, 1, rest.Length);
            return result;
        }

        private static T Pick<T>(IList<T> values, Func<double> random)
        {
            int index = (int)Math.Floor(random() * values.Count);
            return values[Math.Max(0, Math.Min(values.Count - 1, index))];
        }

        private static List<T> Shuffle<T>(IEnumerable<T> values, Func<double> random)
        {
            var result = new List<T>(values);
            for (int i = result.Count - 1; i > 0; i--)
            {
                int j = Math.Max(0, Math.Min(i, (int)Math.Floor(random() * (i + 1))));
                (result[i], result[j]) = (result[j], result[i]);
            }
            return result;
        }
    }
}
