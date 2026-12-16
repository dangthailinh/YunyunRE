using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Denpa
{
    [Serializable]
    internal sealed class Profile
    {
        public int version = 1;
        public int hour = 3, credits = 60, followers = 12, bond = 10, heat;
        public int read, stars, replies, trolls, owned, equipped, solved, endings;
        public int posts, latest = -1, previous = -1, pending, lastAction, lastTip;
        public int streams, bestLive, petAt = -1, chats;
        public int[] records = new int[3];
        public int[] combos = new int[3];

        public static int Count(int value)
        {
            int count = 0;
            for (; value > 0; value &= value - 1) count++;
            return count;
        }

        public static bool Has(int bits, int n) => (bits & (1 << n)) != 0;
        public bool Night => hour % 24 < 6 || hour % 24 >= 19;
        public bool Viral => pending > 0;
        public bool CanPat => hour > petAt;
        public int Day => hour / 24 + 1;
        public string Clock => (hour % 24).ToString("00") + ":00";
        public int Clears => Array.FindAll(records, score => score >= 65000).Length;

        public void Repair()
        {
            if (version != 1) throw new InvalidDataException("Unknown DENPA save format");
            hour = Mathf.Clamp(hour, 0, 10000000);
            credits = Mathf.Clamp(credits, 0, 9999999);
            followers = Mathf.Clamp(followers, 0, 9999999);
            bond = Mathf.Clamp(bond, 0, 100);
            heat = Mathf.Clamp(heat, 0, 100);
            read &= 63;
            stars &= 63;
            replies &= 7;
            trolls &= replies;
            owned &= 63;
            equipped &= owned;
            solved &= 7;
            endings &= 15;
            pending = Mathf.Clamp(pending, 0, 3);
            latest = Mathf.Clamp(latest, -1, 215);
            previous = Mathf.Clamp(previous, -1, 215);
            petAt = Math.Min(hour, petAt);
            if (records == null || records.Length != 3) records = new int[3];
            if (combos == null || combos.Length != 3) combos = new int[3];
            for (int i = 0; i < 3; i++)
            {
                records[i] = Mathf.Clamp(records[i], 0, 100000);
                combos[i] = Mathf.Clamp(combos[i], 0, 999);
            }
        }

        public void Rest()
        {
            hour += 6;
            heat = Math.Max(0, heat - 12);
            bond = Math.Min(100, bond + 2);
        }

        public void Pat()
        {
            if (!CanPat) return;
            petAt = hour;
            bond = Math.Min(100, bond + 8 + Count(equipped));
            heat = Math.Max(0, heat - 5);
        }

        public void Visit(int article)
        {
            if (!Has(read, article))
            {
                read |= 1 << article;
                credits += 8;
                hour++;
            }
        }

        public void Reply(int thread, bool spicy)
        {
            if (Has(replies, thread)) return;
            replies |= 1 << thread;
            if (spicy) trolls |= 1 << thread;
            followers += spicy ? 75 : 35;
            bond = Math.Min(100, bond + (spicy ? 2 : 10));
            heat = Mathf.Clamp(heat + (spicy ? 25 : -10), 0, 100);
            credits += 15;
            hour++;
        }

        public int Reach(int code)
        {
            int theme = code / 36 % 3;
            bool matching = code / 6 % 3 == theme && code % 3 == theme;
            return 45 + (matching ? 120 : 0) + (Has(replies, theme) ? 50 : 0)
                + (Has(solved, theme) ? 80 : 0) + heat + (Night ? 25 : 0);
        }

        public void Publish(int code)
        {
            if (Viral || code == latest || code == previous || code < 0 || code >= 216) return;
            lastTip = Reach(code);
            followers += lastTip;
            previous = latest;
            latest = code;
            pending = 1 + code / 36 % 3;
            lastAction = 0;
            posts++;
            hour++;
        }

        public void Resolve(bool flame)
        {
            if (!Viral) return;
            lastAction = flame ? 1 : 2;
            followers += flame ? 125 : 30;
            heat = Mathf.Clamp(heat + (flame ? 35 : -25), 0, 100);
            bond = Math.Min(100, bond + (flame ? 0 : 12));
            credits += flame ? 10 : 40;
            pending = 0;
            hour++;
        }

        public int FinishLive(int hits, int tips)
        {
            int payout = tips + hits * Count(equipped);
            streams++;
            bestLive = Math.Max(hits, bestLive);
            credits += payout;
            followers += hits * 12;
            bond = Math.Min(100, bond + hits);
            hour += 2;
            return payout;
        }

        public static int Cost(int n) => 30 + 15 * n;
        public void Decorate(int n)
        {
            if (!Has(owned, n))
            {
                if (credits < Cost(n)) return;
                credits -= Cost(n);
                owned |= 1 << n;
            }
            equipped ^= 1 << n;
        }

        public bool Investigate(int clueA, int clueB)
        {
            if (clueA == clueB || !Has(read, clueA) || !Has(read, clueB)) return false;
            int theme = clueA % 3;
            if (theme != clueB % 3 || !Has(replies, theme)) return false;
            if (!Has(solved, theme))
            {
                solved |= 1 << theme;
                credits += 65;
                hour++;
            }
            return true;
        }

        public int FinishTrack(int track, int score, int combo)
        {
            int reward = score / 2000;
            if (score >= 65000 && records[track] < 65000) reward += 100;
            records[track] = Math.Max(records[track], score);
            combos[track] = Math.Max(combos[track], combo);
            credits += reward;
            followers += score / 500;
            hour++;
            return reward;
        }

        public bool Unlocked(int n)
        {
            switch (n)
            {
                case 0: return Has(solved, 0) && posts > 0 && !Viral && Clears > 0;
                case 1: return Has(solved, 1) && bestLive >= 6 && followers >= 500;
                case 2: return Has(solved, 2) && bond >= 75 && Count(equipped) >= 3;
                default: return solved == 7 && Clears == 3 && (endings & 7) == 7;
            }
        }
    }

    internal sealed class Journal
    {
        private readonly string path;
        private bool recovering;
        public Journal(string path) { this.path = path; }

        public Profile Load()
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return new Profile();
            foreach (string name in new[] { path, path + ".bak" })
            {
                if (!File.Exists(name)) continue;
                try
                {
                    string json = File.ReadAllText(name, Encoding.UTF8);
                    if (!json.Contains("\"version\"") || !json.TrimEnd().EndsWith("}")) continue;
                    var data = JsonUtility.FromJson<Profile>(json);
                    if (data == null) continue;
                    data.Repair();
                    recovering = name != path;
                    return data;
                }
                catch (ArgumentException) { }
                catch (InvalidDataException) { }
            }
            throw new InvalidDataException("Both DENPA saves are unreadable");
        }

        public void Save(Profile data)
        {
            data.Repair();
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data), new UTF8Encoding(false));
            if (!File.Exists(path)) File.Move(temp, path);
            else File.Replace(temp, path, recovering ? null : path + ".bak");
            recovering = false;
        }
    }
}
