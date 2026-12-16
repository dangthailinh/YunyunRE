using System;
using System.Collections;
using System.IO;
using System.Linq;
using App;
using GameStateStructure;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace Denpa
{
    public sealed partial class Entry
    {
        private string report;
        private int checks;
        private string qaError;
        private Keyboard qaKeys;

        private void Report(string line)
        {
            File.AppendAllText(report, line + Environment.NewLine);
        }

        private void CaptureError(string message, string stack, LogType type)
        {
            if ((type == LogType.Exception || type == LogType.Error) && stack.Contains("Denpa."))
                qaError = message + " " + stack;
        }

        private void Check(bool result, string label)
        {
            if (!result) throw new InvalidOperationException(label);
            checks++;
        }

        private IEnumerator RunChecks()
        {
            AudioListener.volume = 0f;
            report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "denpa-qa.txt"));
            File.WriteAllText(report, "DENPA QA " + DateTime.UtcNow.ToString("s") + " UTC\n");
            Application.logMessageReceived += CaptureError;
            var run = Exercise();
            while (true)
            {
                try
                {
                    if (qaError != null) throw new Exception(qaError);
                    if (!run.MoveNext()) { Report("PASS ALL   " + checks); break; }
                }
                catch (Exception ex)
                {
                    Report("FAIL " + ex);
                    break;
                }
                yield return run.Current;
            }
            Application.logMessageReceived -= CaptureError;
            if (qaKeys != null) InputSystem.RemoveDevice(qaKeys);
            Close();
            Application.Quit();
        }

        private void Press(params Key[] keysDown)
        {
            InputSystem.QueueStateEvent(qaKeys, new KeyboardState(keysDown));
            InputSystem.QueueStateEvent(qaKeys, new KeyboardState());
        }

        private void Click(string id)
        {
            var root = opened ? screen : launcher;
            var button = root.GetComponentsInChildren<Button>().SingleOrDefault(item => item.name == id);
            Check(button && button.interactable, "Missing button " + id + " on " + page);
            button.onClick.Invoke();
        }

        private void CheckPointer(Button target)
        {
            var current = EventSystem.current;
            var rect = (RectTransform)target.transform;
            var pointer = new PointerEventData(current)
            {
                position = GameCamera.WorldToScreenPoint(rect.TransformPoint(rect.rect.center))
            };
            var results = new List<RaycastResult>();
            current.RaycastAll(pointer, results);
            var hit = results.FirstOrDefault().gameObject;
            var actual = hit ? hit.GetComponentInParent<Button>() : null;
            Check(actual == target, "Pointer blocked: " + target.name + " by " + hit + " on " + page);
        }

        private void VerifyScreen()
        {
            Canvas.ForceUpdateCanvases();
            if (ending >= 0) Check(storyPrinter && storyActor.GetComponent<Image>().sprite, "Story actor");
            else Check(opened && pet && pet.sprite && roomLoaded, "Room assets on " + page);
            foreach (var label in screen.GetComponentsInChildren<Text>())
            {
                if (string.IsNullOrEmpty(label.text)) continue;
                Check(label.font && label.cachedTextGenerator.characterCountVisible > 0, "Empty label " + label.text);
                var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
                settings.resizeTextForBestFit = false;
                settings.fontSize = label.resizeTextMinSize;
                float height = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit;
                Check(height <= label.rectTransform.rect.height + 2, "Overflow " + label.text);
            }
            foreach (var button in screen.GetComponentsInChildren<Button>())
            {
                var corners = ScreenCorners((RectTransform)button.transform);
                Check(corners[0].x >= -1 && corners[0].y >= -1 && corners[2].x <= Screen.width + 1 &&
                      corners[2].y <= Screen.height + 1, "Off screen " + button.name);
            }
        }

        private void CheckSave()
        {
            string test = Path.Combine(Application.temporaryCachePath, "denpa-check-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new Journal(test);
                var p = store.Load();
                p.Visit(2);
                p.FinishTrack(1, 93420, 22);
                store.Save(p);
                p.Visit(3);
                store.Save(p);
                Check(store.Load().read == 12, "Save slots");
                File.WriteAllText(test, "{");
                p = store.Load();
                Check(p.read == 4 && p.records[1] == 93420 && p.combos[1] == 22, "Backup recovery");
                p.hour = -4;
                p.bond = 812;
                p.equipped = 63;
                p.Repair();
                store.Save(p);
                Check(store.Load().hour == 0 && p.bond == 100 && p.equipped == 0, "Repair");
                File.WriteAllText(test, "{}");
                File.WriteAllText(test + ".bak", "{}");
                bool rejected = false;
                try { store.Load(); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "Unreadable profile protection");
                Report("PASS isolated JSON save / corrupt primary / recovery / repair");
            }
            finally
            {
                foreach (string suffix in new[] { "", ".bak", ".tmp" }) File.Delete(test + suffix);
            }
        }

        private Camera GameCamera => Current().GameUI.UIStack.GetComponent<Canvas>().worldCamera;

        private Vector3[] ScreenCorners(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++) corners[i] = GameCamera.WorldToScreenPoint(corners[i]);
            return corners;
        }

        // The test window can be hidden. Read the game's own UI camera, including its image effects.
        private Color32[] Capture(string id, bool room = false)
        {
            bool png = Environment.GetCommandLineArgs().Contains("-denpa-capture");
            if (!png && !room) return null;
            Canvas.ForceUpdateCanvases();
            var cam = GameCamera;
            var prior = RenderTexture.active;
            var target = cam.targetTexture;
            var rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                tex.Apply();
                if (png && id != null)
                {
                    var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build/denpa/checks"));
                    Directory.CreateDirectory(folder);
                    File.WriteAllBytes(Path.Combine(folder, id + ".png"), tex.EncodeToPNG());
                }
                if (!room) return null;
                var corners = ScreenCorners(petSpot);
                return tex.GetPixels((int)corners[0].x, (int)corners[0].y, (int)(corners[2].x - corners[0].x),
                    (int)(corners[2].y - corners[0].y)).Select(color => (Color32)color).ToArray();
            }
            finally
            {
                cam.targetTexture = target;
                RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(tex);
            }
        }

        private IEnumerator CheckMotion(string key)
        {
            SetMotion(key);
            yield return new WaitForEndOfFrame();
            pet.enabled = false;
            yield return new WaitForEndOfFrame();
            var background = Capture(null, true);
            pet.enabled = true;
            yield return new WaitForEndOfFrame();
            var visible = Capture(key, true);
            Check(background.Length == visible.Length, "Room size changed during pixel check");
            int changed = 0;
            for (int i = 0; i < visible.Length; i++)
                if (Math.Abs(visible[i].r - background[i].r) + Math.Abs(visible[i].g - background[i].g) > 65) changed++;
            Check(changed > visible.Length / 45, "Invisible sprite " + key + " " + pet.sprite.name + " size=" + pet.sprite.rect + " vertices=" + pet.sprite.vertices.Length);
            var first = pet.sprite;
            float deadline = Time.realtimeSinceStartup + 1.2f;
            while (pet.sprite == first && Time.realtimeSinceStartup < deadline) yield return null;
            Check(pet.sprite && pet.sprite != first, "Frozen animation " + key);
            Report(key + " visible " + (100f * changed / visible.Length).ToString("0.0") +
                "% of character area, " + frames.Sprites.Count + " frames, advancing");
        }

        private IEnumerator Playback()
        {
            Key[] lanes = { Key.S, Key.D, Key.K, Key.L };
            Click("nav6");
            for (int index = 0; index < Tracks.Name.Length; index++)
            {
                Click("track" + index);
                int next = 0;
                int framesRendered = 0;
                double worstDrift = 0;
                float timeout = Time.realtimeSinceStartup + 55;
                Report("Playing " + Tracks.Name[index] + "  " + notes.Count + " notes");
                while (playing)
                {
                    double now = SongTime();
                    if (Time.realtimeSinceStartup > timeout) throw new TimeoutException("Song playback");
                    if (now >= .5 && now <= Tracks.End(index) - .5)
                    {
                        if (!source.isPlaying) throw new InvalidOperationException("Audio stopped early");
                        worstDrift = Math.Max(worstDrift, Math.Abs(now - source.timeSamples / (double)Tracks.Rate));
                    }
                    while (next < notes.Count && now >= notes[next].At - .02)
                    {
                        var first = notes[next++];
                        if (next < notes.Count && notes[next].At == first.At)
                            Press(lanes[first.Lane], lanes[notes[next++].Lane]);
                        else Press(lanes[first.Lane]);
                    }
                    framesRendered++;
                    yield return null;
                }
                Report("Result " + Score + "  perfect=" + perfect + " good=" + good + " missed=" + misses + " stray=" + stray +
                    " frames=" + framesRendered + " audio drift max=" + (worstDrift * 1000).ToString("0") + " ms");
                Check(results && next == notes.Count && Score >= 95000 && stray == 0, "Realtime keyboard playthrough");
                Check(worstDrift <= WindowSec, "Music clock drift");
                Click("tracks");
                yield return null;
            }
            Report("PASS full playback through Unity keyboard and audio mixer");
        }

        private IEnumerator Exercise()
        {
            CheckSave();
            float deadline = Time.realtimeSinceStartup + 50;
            while (!launcher || !launcher.gameObject.activeInHierarchy || !CanOpen())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    var state = Current();
                    throw new InvalidOperationException("Title timeout: " + state + " view=" + titleView?.GetValue(state) +
                        " active=" + string.Join(",", GameStateManager.All.GetAllStates<AppGameState>().Select(x => x.GetType().Name)));
                }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.55f);
            Check(CanOpen(), "Title ready");
            var title = Current();
            var stack = title.GameUI.UIStack;
            int originalDepth = stack.Count;
            Capture("title");
            CheckPointer(launcher.GetComponent<Button>());
            qaKeys = InputSystem.AddDevice<Keyboard>();
            Press(Key.F8);
            yield return null;
            yield return null;
            while (transitioning && Time.realtimeSinceStartup < deadline) yield return null;
            Check(opened && Current() == host && stack.Count == originalDepth + 1, "F8 scene push");
            Press(Key.Escape);
            yield return null;
            yield return null;
            while ((transitioning || !CanOpen()) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(!opened && Current() == title && stack.Count == originalDepth, "Escape scene pop");
            Report("PASS Unity keyboard F8 / Escape");
            yield return new WaitForSecondsRealtime(.3f);
            Click("open");
            while (transitioning && Time.realtimeSinceStartup < deadline) yield return null;
            Check(opened && Current() == host && stack.Count == originalDepth + 1, "Menu scene push");
            Check(stage.IsChildOf(stack.transform) && !GetComponent<Canvas>(), "Native UI stack");
            Report("Scene " + host + " vi=" + vi + " " + Screen.width + "x" + Screen.height + " font=" + font.name +
                " room=" + roomLoaded + " frames=" + frames?.Sprites.Count);
            yield return new WaitForSecondsRealtime(.45f);
            Capture("home");
            foreach (var target in screen.GetComponentsInChildren<Button>()) CheckPointer(target);
            VerifyScreen();
            Check(font.HasCharacter('đ') && font.HasCharacter('ậ'), "Vietnamese glyphs");
            foreach (var key in new[] { "FUWAFUWA", "YURAYURA", "YUBIFURI", "TAIL", "DEKAI", "HARITSUKI", "YUKKURI" })
            {
                var motionTest = CheckMotion(key);
                while (motionTest.MoveNext()) yield return motionTest.Current;
            }
            for (int language = 0; language < 2; language++)
            {
                vi = language == 0;
                data = new Profile();
                results = false;
                GoWeb(-1);
                Navigate(Page.Web);
                Click("pet");
                int afterPat = data.bond;
                Click("pet");
                Check(data.bond == afterPat && afterPat == 18, "Pet cooldown");
                Click("chat");
                if (!GameConfig.I.InGameConfig.VoiceOff)
                {
                    Check(voice != null && mouth.IsPlaying, "YunYun voice binding");
                    float waitVoice = Time.realtimeSinceStartup + 3;
                    while (voice.IsLoading && Time.realtimeSinceStartup < waitVoice) yield return null;
                    Check(voice.IsValid && pet.sprite, "YunYun voice loaded");
                }
                Click("nap");
                Check(!data.Night && data.CanPat, "Daylight");
                Click("nav4");
                Click("buy0");
                Click("buy0");
                Click("buy0");
                Check(data.credits == 30 && data.equipped == 1, "Decor toggle");
                data.Decorate(5);
                Check(data.owned == 1, "Insufficient funds");
                foreach (string art in decorArt)
                    Check(Resources.Load<Sprite>("Sprites/" + art), "Missing Sprite " + art);
                VerifyScreen();
                yield return null;
                Click("nav0");
                Click("article0");
                Click("bookmark");
                Click("stars");
                Click("article0");
                Click("back");
                Click("forward");
                Check(history[cursor] == 0 && data.stars == 1 && data.credits == 38, "Bookmarks and repeat rewards");
                Click("nav5");
                Click("clue0");
                Click("clue1");
                Check(!data.Investigate(0, 1) && data.solved == 0, "Invalid pair");
                clue = -1;
                for (int i = 0; i < 3; i++)
                {
                    Click("nav0");
                    Click("article" + i);
                    Click("pair");
                    VerifyScreen();
                    Click("discuss");
                    if (vi && i == 1) Capture("forum");
                    Click("reply" + ((i + language) % 2));
                    VerifyScreen();
                    Click("case");
                    Click("clue" + i);
                    Click("clue" + (i + 3));
                    Check(Profile.Has(data.solved, i), "Case " + i);
                    yield return null;
                }
                Check(data.read == 63 && data.solved == 7, "All cases");
                Click("nav2");
                if (vi) Capture("post");
                Click("next1");
                Click("prev1");
                for (int i = 0; i < 3; i++)
                {
                    draft = i * 43;
                    Draw();
                    Click("publish");
                    Check(data.pending == i + 1, "Drama branch");
                    VerifyScreen();
                    Click(i == 1 ? "calm" : "flame");
                    int count = data.posts;
                    data.Publish(draft);
                    Check(data.posts == count && !data.Viral, "Duplicate blocked");
                    Click("roll");
                    yield return null;
                }
                Check(Enumerable.Range(0, 216).Select(Sentence).Distinct().Count() == 216, "216 distinct posts");
                Report("PASS " + (vi ? "VI" : "EN") + " desktop / pet / clock / web / threads / posts / drama / clues");
                Click("nav3");
                Click("goLive");
                Click("send" + (request + 1) % 3);
                Click("send" + request);
                Check(hits == 0, "Wrong live reply and double tap");
                until = 0;
                UpdateLive();
                until = 0;
                UpdateLive();
                Check(answered && hits == 0, "Live timeout");
                Click("nav3");
                Check(data.streams == 0, "Live cancel");
                Click("goLive");
                VerifyScreen();
                yield return null;
                if (vi) Capture("live");
                CheckPointer(panel.Find("send0").GetComponent<Button>());
                for (int i = 0; i < 10; i++)
                {
                    Click("send" + request);
                    if (i == 0 && !GameConfig.I.InGameConfig.VoiceOff)
                    {
                        yield return new WaitForSecondsRealtime(.15f);
                        Check(voice != null && voice.IsValid && webcam.isActiveAndEnabled, "Q-chan live voice");
                    }
                    until = 0;
                    UpdateLive();
                }
                Check(data.bestLive == 10 && data.streams == 1 && hits == 10, "Live streak");
                Click("nav4");
                for (int i = 1; i < 6; i++) Click("buy" + i);
                Check(data.equipped == 63, "All decorations");
                for (int i = 0; i < 3; i++) { Click("chat"); Click("pat"); }
                Click("nav4");
                if (vi) Capture("room");
                Click("nav6");
                VerifyScreen();
                if (vi) Capture("tracks");
                Click("track0");
                RenderNotes(Tracks.Beat(0) * 4);
                VerifyScreen();
                yield return new WaitForSecondsRealtime(.4f);
                if (vi)
                {
                    Strike(notes[0].Lane, notes[0].At);
                    yield return new WaitForSecondsRealtime(.1f);
                    RenderNotes(notes[0].At + .1);
                    Capture("rhythm");
                }
                Check(source.isPlaying && source.timeSamples > 0 && source.outputAudioMixerGroup != null, "Scheduled audio");
                Press(Key.S, Key.D, Key.K, Key.L);
                yield return null;
                yield return null;
                Check(stray == 4, "SD K L bindings");
                Click("abort");
                Check(!playing && !pausedBgm && !source.isPlaying, "Song cancel");
                Click("track0");
                Strike(notes[0].Lane, notes[0].At + .1);
                Strike(notes[0].Lane, notes[0].At + .1);
                RenderNotes(Tracks.End(0));
                Check(good == 1 && misses == notes.Count - 1 && stray == 1 && data.Clears == 0, "Good / stray / misses");
                Click("again");
                Click("abort");
                for (int i = 0; i < 3; i++)
                {
                    Click("track" + i);
                    foreach (var note in notes)
                    {
                        RenderNotes(note.At);
                        Strike(note.Lane, note.At);
                    }
                    RenderNotes(Tracks.End(i));
                    Check(perfect == notes.Count && maxCombo == notes.Count && data.records[i] == 100000, "Chart " + i);
                    VerifyScreen();
                    if (vi && i == 0) Capture("result");
                    Click("tracks");
                    yield return null;
                }
                Report("PASS stream / shop / scheduled PCM / timing / cancel / 3 charts");
                Click("gallery");
                if (vi) Capture("gallery");
                for (int i = 0; i < 4; i++)
                {
                    Click("ending" + i);
                    for (int cue = 0; cue < 3; cue++)
                    {
                        yield return null;
                        if (storyPrinter.IsProcessing) Click("advance");
                        Check(storyPrinter.Message.text == lines[cue] && cue == beat, "ANovel dialogue");
                        VerifyScreen();
                        if (vi && cue == 1)
                        {
                            yield return new WaitForSecondsRealtime(.23f);
                            Capture("ending" + i);
                        }
                        Click("advance");
                    }
                    Check(ending < 0 && gallery, "Gallery restored");
                    yield return null;
                }
                Check(data.endings == 15 && data.Clears == 3, "Gallery");
                Click("goal");
                Click("ending0");
                Click("return");
                Report("PASS four endings / replay");
            }
            if (Environment.GetCommandLineArgs().Contains("-denpa-playback"))
            {
                vi = true;
                var playback = Playback();
                while (playback.MoveNext()) yield return playback.Current;
            }
            deadline = Time.realtimeSinceStartup + 12;
            Click("close");
            while ((transitioning || !CanOpen()) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(!opened && Current() == title && !pausedBgm && stack.Count == originalDepth, "Input restored");
            yield return new WaitForSecondsRealtime(.4f);
            Click("open");
            while (transitioning && Time.realtimeSinceStartup < deadline) yield return null;
            Click("close");
            while ((transitioning || !CanOpen()) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(!opened && Current() == title && stack.Count == originalDepth, "Reopen");
            Report("PASS close / reopen / input restored");
        }
    }
}
