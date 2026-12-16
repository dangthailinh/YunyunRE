using System;
using System.Collections.Generic;
using App;
using App.InGame;
using ILib.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private const double WindowSec = .136, ApproachSec = 1.08;
        private readonly string[] keys = { "S", "D", "K", "L" };
        private readonly string[] shades = { Pink, Mint, Mint, Pink };
        private readonly Image[] tiles = new Image[24], lights = new Image[4];
        private AudioSource source;
        private AudioClip songClip;
        private List<Tracks.Note> notes;
        private Text points, comboLabel;
        private UIPerfectEffect judgment;
        private InGamePlayerCharaController performer;
        private SpriteAnimation[] layers;
        private float resetAt;
        private readonly UIJudgeEffect[] hitsFx = new UIJudgeEffect[4];
        private int track, combo, maxCombo, perfect, good, misses, stray;
        private bool playing, pausedBgm, results;
        private Image progress;
        private double startDsp;
        private int Score => Math.Max(0, ((perfect * 100 + good * 70 - stray * 12) * 1000) / notes.Count);

        private void Music()
        {
            if (playing) { DrawLanes(); return; }
            if (results)
            {
                Heading(Tracks.Name[track] + "   /   " + (Score >= 65000 ? "CLEAR" : "RETRY"),
                    L("Kỷ lục   ", "Best   ") + data.records[track].ToString("N0"));
                var award = Actor(Node(panel, "Rank", 37, 140, 196, 124));
                PlayMotion(award, Score >= 65000 ? "yunyun_RAPPA" : "yunyun_DENPAJUSHIN");
                Label(panel, Score.ToString("N0"), 217, 137, 538, 128, 74, Mint, TextAnchor.MiddleCenter);
                Graphic(panel, Score >= 95000 ? "rank_s" : Score >= 80000 ? "rank_a" : Score >= 65000 ? "rank_b" : "rank_c", 775, 147, 92, 100, true);
                Label(panel, "PERFECT   " + perfect + "      GOOD   " + good + "      MISS   " + misses, 28, 280, 914, 65, 26, White, TextAnchor.MiddleCenter);
                Label(panel, "MAX COMBO   " + maxCombo + L("      Bấm thừa   ", "      Stray   ") + stray, 28, 359, 914, 65, 23, Pink, TextAnchor.MiddleCenter);
                Btn(panel, "tracks", L("Chọn bài", "Tracks"), 28, 503, 446, 82, () => { results = false; Draw(); }, Plum, 24);
                Btn(panel, "again", L("Chơi lại", "Retry"), 495, 503, 446, 82, () => StartSong(track), Rose, 24);
                return;
            }
            Heading("DENPA OVERLOAD", L("Bấm S D K L hoặc nhấn phím trên màn khi nốt chạm vạch. Qua bài từ 65.000 điểm.",
                "Press S D K L or tap the keys as notes hit the line. Clear at 65,000 points."));
            string[] levels = { L("Dễ", "Easy"), L("Khó", "Hard"), L("Điên", "Insane") };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                var row = Btn(panel, "track" + i, "", 28, 143 + 152 * i, 916, 134, () => StartSong(n), data.records[i] >= 65000 ? Teal : Tile);
                Label(row, Tracks.Name[i], 24, 9, 640, 59, 27, White);
                Label(row, levels[i] + "    /    " + Tracks.Bpm[i] + " BPM    /    " + Tracks.Chart(i).Count + L(" nốt", " notes"), 24, 72, 590, 46, 20, Mint);
                Label(row, data.records[i].ToString("N0"), 658, 13, 231, 58, 28, Gold, TextAnchor.MiddleRight);
                Label(row, "COMBO   " + data.combos[i], 658, 73, 231, 44, 18, Lilac, TextAnchor.MiddleRight);
            }
        }

        private void StartSong(int n)
        {
            StopSong();
            if (!songClip || n != track)
            {
                if (songClip) Destroy(songClip);
                songClip = Tracks.Render(n);
            }
            track = n;
            if (!source)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                var groups = SoundManager.Mixer.FindMatchingGroups("Song");
                if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
            }
            source.clip = songClip;
            source.volume = .86f;
            notes = Tracks.Chart(track);
            combo = maxCombo = perfect = good = misses = stray = 0;
            results = false;
            playing = true;
            speech = L("Bốn tiếng đếm rồi vào nhịp! Trượt thì cứ đánh tiếp. Esc để về chọn bài.", "Four clicks, then hit the beat! Keep going after a miss. Esc returns to tracks.");
            Draw();
            sound.Bgm.Pause(.1f);
            pausedBgm = true;
            startDsp = AudioSettings.dspTime + .18;
            source.PlayScheduled(startDsp);
        }

        private void StopSong()
        {
            if (source) source.Stop();
            playing = false;
            if (pausedBgm)
            {
                pausedBgm = false;
                sound.Bgm.Resume(.15f);
            }
        }

        private void DrawLanes()
        {
            Label(panel, Tracks.Name[track], 28, 12, 628, 52, 25, Mint);
            points = Label(panel, "0", 677, 12, 267, 52, 29, Gold, TextAnchor.MiddleRight);
            progress = Box(panel, 28, 70, 1, 5, Pink);
            var viewport = Graphic(panel, "WebCamBG", 684, 96, 257, 194).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var template = Prefab("UI/UIInGame").GetComponentInChildren<InGamePlayerCharaController>(true);
            performer = Instantiate(template, viewport, false);
            var root = (RectTransform)performer.transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
            root.anchoredPosition = new Vector2(0, 0);
            root.localScale = Vector3.one * .255f;
            performer.gameObject.SetActive(true);
            performer.GetComponent<CanvasGroup>().alpha = 1;
            layers = performer.GetComponentsInChildren<SpriteAnimation>(true);
            var keyboard = root.Find("Keybord").GetComponent<SpriteAnimation>();
            if (Profile.Has(data.equipped, 5)) keyboard.Data = Motion("InGameKeybord_SF");
            else if (Profile.Has(data.equipped, 3)) keyboard.Data = Motion("InGameKeybord_Gold");
            performer.Play(InGamePlayerCharaController.AnimationType.IdleA);
            resetAt = 0;
            var feedback = Node(panel, "Judgment", 812, 454, 0, 0);
            judgment = Instantiate(Prefab("InGame/Perfect").GetComponent<UIPerfectEffect>(), feedback, false);
            judgment.transform.localScale = Vector3.one * .75f;
            judgment.GetComponent<CanvasGroup>().blocksRaycasts = false;
            judgment.gameObject.SetActive(false);
            var impact = Prefab("InGame/JudgeEffect").GetComponent<UIJudgeEffect>();
            var pool = new Queue<UIJudgeEffect>();
            var active = new List<UIJudgeEffect>();
            for (int i = 0; i < 4; i++)
            {
                int n = i, x = 28 + i * 161;
                Box(panel, x, 89, 156, 408, Ink);
                lights[i] = Box(panel, x, 393, 156, 104, "33255A");
                Box(panel, x, 467, 156, 5, shades[i]);
                var origin = Node(panel, "Impact", x + 78, 469, 0, 0);
                var fx = hitsFx[i] = Instantiate(impact, origin, false);
                fx.GetComponent<CanvasGroup>().blocksRaycasts = false;
                fx.Init(pool, active);
                fx.gameObject.SetActive(true);
                fx.Hide();
                fx.transform.localScale = Vector3.one * (fx.SlimMode ? .89f : .49f);
                Btn(panel, "lane" + n, keys[n], x, 502, 156, 96, () => Strike(n, SongTime()), i == 0 || i == 3 ? Rose : Teal, 32, true);
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = Graphic(panel, "pink_note", 0, 0, 154, 48);
                tiles[i].gameObject.SetActive(false);
            }
            Graphic(panel, "COMBO", 711, 307, 202, 38, true);
            comboLabel = Label(panel, "0", 682, 339, 263, 74, 56, White, TextAnchor.MiddleCenter);
            Btn(panel, "abort", L("Dừng  [Esc]", "Stop  [Esc]"), 690, 523, 246, 65, () => Navigate(Page.Music));
        }

        private double SongTime() => AudioSettings.dspTime - startDsp;

        private void Strike(int lane, double now)
        {
            if (!playing || now < 0) return;
            lights[lane].color = Paint(shades[lane]);
            Tracks.Note best = null;
            double gap = WindowSec;
            foreach (var note in notes)
            {
                if (note.At > now + WindowSec) break;
                if (note.Done || note.Lane != lane || Math.Abs(note.At - now) > gap) continue;
                best = note;
                gap = Math.Abs(note.At - now);
            }
            if (best == null)
            {
                stray++;
                combo = 0;
                Judge(null, 0);
                return;
            }
            best.Done = true;
            combo++;
            maxCombo = Math.Max(maxCombo, combo);
            if (gap <= .068) perfect++;
            else good++;
            Judge(best, now - best.At);
            if (combo % 8 == 0) Celebrate();
        }

        private void Judge(Tracks.Note note, double diff)
        {
            var status = JudgeStatus.Miss;
            var timing = UIPerfectEffect.Type.None;
            if (note != null)
            {
                bool precise = Math.Abs(diff) <= .068;
                status = precise ? JudgeStatus.SuperPerfect : JudgeStatus.Good;
                if (!precise) timing = diff < 0 ? UIPerfectEffect.Type.Fast : UIPerfectEffect.Type.Late;
                int lane = note.Lane;
                var fx = hitsFx[lane];
                var hit = new DefaultNoteData(new YYNoteEditor.SingleNoteData { Lane = lane + 2 }, note.At);
                fx.Play(hit, NoteDataInfo.ToDefaultNoteType(lane + 2), precise, timing);
                ((RectTransform)fx.transform).anchoredPosition = Vector2.zero;
                Effect(precise ? SoundID.Game.Perfect : SoundID.Game.Good);
                if (combo % 16 == 0)
                {
                    performer.Play(InGamePlayerCharaController.AnimationType.Enter);
                    resetAt = Time.unscaledTime + .85f;
                }
            }
            else
            {
                performer.Play(InGamePlayerCharaController.AnimationType.Miss);
                resetAt = Time.unscaledTime + .55f;
            }
            judgment.Show(status, timing);
            points.text = Score.ToString("N0");
            comboLabel.text = combo.ToString();
            comboLabel.color = Paint(combo >= 16 ? Pink : White);
        }

        private void UpdateSong(int keysDown)
        {
            double now = SongTime();
            if (Time.unscaledTime >= resetAt)
            {
                var pose = combo < 8 ? InGamePlayerCharaController.AnimationType.IdleA :
                    combo < 24 ? InGamePlayerCharaController.AnimationType.IdleB : InGamePlayerCharaController.AnimationType.IdleC;
                performer.Play(pose);
                float phase = (float)(Math.Max(0, now) / Tracks.Beat(track) % 1);
                foreach (var layer in layers)
                    if (layer.gameObject.activeSelf && layer.IsLoop()) layer.Normalize = phase;
            }
            else
            {
                foreach (var layer in layers)
                    if (layer.gameObject.activeSelf && !layer.IsLoop()) layer.Evaluate(Time.deltaTime);
            }
            for (int i = 0; i < 4; i++)
                if ((keysDown & (1 << i)) != 0) Strike(i, now);
            RenderNotes(now);
        }

        private void RenderNotes(double now)
        {
            if (!playing) return;
            int shown = 0;
            foreach (var note in notes)
            {
                if (note.Done) continue;
                double offset = note.At - now;
                if (offset > ApproachSec) break;
                if (offset < -WindowSec)
                {
                    misses++;
                    combo = 0;
                    note.Done = true;
                    Judge(null, 0);
                    continue;
                }
                var tile = tiles[shown++];
                tile.gameObject.SetActive(true);
                tile.rectTransform.anchoredPosition = new Vector2(29 + 161 * note.Lane, -445 + (float)(offset / ApproachSec * 369));
                tile.sprite = art[note.Lane == 0 || note.Lane == 3 ? "pink_note" : "green_note"];
            }
            for (int i = shown; i < tiles.Length; i++) tiles[i].gameObject.SetActive(false);
            foreach (var light in lights) light.color = Color.Lerp(light.color, Paint("33255A"), Time.unscaledDeltaTime * 12);
            progress.rectTransform.sizeDelta = new Vector2(916 * Mathf.Clamp01((float)(now / Tracks.End(track))), 5);
            if (now < Tracks.End(track)) return;
            StopSong();
            int reward = data.FinishTrack(track, Score, maxCombo);
            results = true;
            Effect(SoundID.Game.BuzzResult);
            Commit("+" + reward + " DP   " + (Score >= 65000 ? L("Đánh cháy mẹ bàn phím!", "You cooked that keyboard!") :
                L("Nghe tiếng trống rồi gõ theo. Đừng đập như đòi nợ!", "Follow the kick. Those keys don't owe you money!")));
        }
    }
}
