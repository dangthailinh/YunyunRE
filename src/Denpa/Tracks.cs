using System;
using System.Collections.Generic;
using UnityEngine;

namespace Denpa
{
    internal static class Tracks
    {
        internal const int Rate = 44100;
        internal static readonly int[] Bpm = { 120, 144, 168 };
        internal static readonly string[] Name = { "Altar.exe", "Tomorrow's Chat", "Snooze // 03:01" };
        private static readonly int[][] Melody = {
            new[] { 0,2,4,7, 6,4,2,4, 0,2,4,2, 1,2,1,4 },
            new[] { 7,4,6,7, 9,7,6,4, 5,4,2,0, 1,4,5,6 },
            new[] { 0,4,7,9, 6,7,5,4, 2,6,9,11, 10,9,6,4 }
        };
        private static readonly int[][] Roots = {
            new[] { 0,5,3,4 }, new[] { 5,3,0,4 }, new[] { 3,4,2,5,1,4,0,0 }
        };
        private static readonly int[] Scale = { 0,2,4,5,7,9,11 };
        internal static int Bars(int track) => 16 + 4 * track;
        internal static double Beat(int track) => 60.0 / Bpm[track];
        internal static double End(int track) => (Bars(track) * 4 + 5) * Beat(track);

        internal sealed class Note
        {
            public readonly int Lane;
            public readonly double At;
            public bool Done;
            public Note(int lane, double at) { Lane = lane; At = at; }
        }

        internal static List<Note> Chart(int track)
        {
            var notes = new List<Note>();
            int[] lanes = { 0,1,3,2, 1,0,2,3, 3,1,2,0, 2,1,0,3 };
            for (int bar = 0; bar < Bars(track); bar++)
            {
                for (int tick = 0; tick < 8; tick++)
                {
                    bool extra = track == 1 && tick == (bar % 2 == 0 ? 5 : 3);
                    if (track == 2) extra = tick != 7 && (bar % 4 != 0 || tick == 3);
                    if (tick % 2 != 0 && !extra) continue;
                    int lane = (lanes[(bar * 4 + tick / 2) % 16] + bar / 4 + 2 * (tick % 2)) % 4;
                    double at = (4 + bar * 4 + tick * .5) * Beat(track);
                    notes.Add(new Note(lane, at));
                    if (track == 2 && bar % 4 == 3 && tick == 6)
                        notes.Add(new Note((lane + 2) % 4, at));
                }
            }
            return notes;
        }

        private static double Frequency(int degree, int track)
        {
            int semis = track * 2 + Scale[degree % 7] + 12 * (degree / 7);
            return 261.625565 * Math.Pow(2.0, semis / 12.0);
        }

        // Render the count-in and every instrument to the same sample clock used by the chart.
        internal static AudioClip Render(int track)
        {
            double beat = Beat(track);
            var samples = new float[(int)((End(track) + .5) * Rate)];
            int noise = 17;
            for (int tick = 0; tick < 8 * (Bars(track) + 1); tick++)
            {
                int start = (int)(tick * beat * .5 * Rate);
                int length = (int)(beat * .5 * Rate);
                int bar = Math.Max(0, tick / 8 - 1);
                int chord = Roots[track][bar % Roots[track].Length];
                int degree = Melody[track][tick / 2 % 16] + (bar / 4 % 2) * 2;
                double lead = Frequency(degree, track);
                double bass = Frequency(chord, track) * .25;
                double arp = Frequency(chord + (tick % 3) * 2, track) * 2;
                for (int j = 0; j < length; j++)
                {
                    double t = j / (double)Rate;
                    double env = Math.Min(1.0, j / 160.0) * (1.0 - j / (double)length);
                    noise = unchecked(noise * 1664525 + 1013904223);
                    double hiss = noise / 2147483648.0;
                    double value = 0;
                    if (tick % 2 == 0)
                        value += .36 * Math.Sin(6.283185 * (52 * t + 2.7 * (1 - Math.Exp(-42 * t)))) * Math.Exp(-21 * t);
                    if (tick >= 8)
                    {
                        value += .18 * Math.Sin(6.283185 * bass * t);
                        value += .045 * Math.Sin(6.283185 * arp * t);
                        if (tick % 2 == 0 || track == 2)
                            value += .135 * (1 - 4 * Math.Abs((lead * t % 1) - .5));
                        if (tick % 4 == 2) value += .2 * hiss * Math.Exp(-23 * t);
                        if (tick % 2 == 1) value += .11 * hiss * Math.Exp(-75 * t);
                    }
                    samples[start + j] = (float)(value * env);
                }
            }
            var clip = AudioClip.Create(Name[track], samples.Length, 1, Rate, false);
            if (!clip.SetData(samples, 0)) throw new InvalidOperationException("PCM upload failed");
            return clip;
        }
    }
}
