using ANovel;
using ANovel.Core;
using ANovel.Engine;
using App;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed class StoryPrinter : TextPrinterBase
    {
        internal Text Speaker;
        internal Text Message;

        protected override void SetName(string name) => Speaker.text = name;
        protected override void SetMessage(string text) => Message.text = text;
        protected override void AddMessage(string text) => Message.text += text;

        internal void Print(string name, string line)
        {
            var env = new EnvData();
            env.SetSingle(new MessageEnvData { Name = name, Chara = name, RawText = line, Message = line });
            Speed = GameConfig.I.SystemConfig.TextSpeed.ToSpeedValue() * .23f;
            Set(null, env, new MetaData());
            OnUpdate(new EngineTime());
        }
    }

    public sealed partial class Entry
    {
        private readonly EngineTime storyClock = new EngineTime();
        private StoryPrinter storyPrinter;
        private SpriteAnimation storyActor;
        private string[] lines;
        private int beat;
        private Text nextLabel;

        // Each ending has three cues. Animations are looked up in the installed game's resources.
        private static readonly string[,] StoryMotions = {
            { "yunyun_DENPAJUSHIN", "yunyun_RAPPA", "DesktopYunYunHARITSUKI" },
            { "Qchan_Listening", "DesktopQChan", "InGameYunYunFAV" },
            { "InGameYunYunBM", "yunyun_DENPAJUSHIN", "DesktopYunYunFUWAFUWA" },
            { "DesktopYunYunFUWAFUWA", "Qchan_Listening", "yunyun_BYEBYE" }
        };

        private void EndingPage()
        {
            lines = StoryLines();
            panel = Node(screen, "Epilogue", 0, 0, 1536, 864);
            Box(panel, 0, 0, 1536, 864, ending == 3 ? "FFAB9C38" : "130E3433");
            var heading = Graphic(panel, "title_message_frame", 65, 43, 476, 76);
            Label(heading.transform, EndingName(ending), 24, 4, 428, 68, 29, Pink);
            var anchor = Node(panel, "Cast", 281, 38, 974, 575);
            storyActor = Actor(anchor);
            var dialogue = Graphic(panel, "title_message_frame", 106, 578, 1324, 254);
            var speaker = Label(dialogue.transform, "", 40, 15, 820, 49, 25, Mint);
            var message = Label(dialogue.transform, "", 40, 65, 1244, 96, 25);
            storyPrinter = dialogue.gameObject.AddComponent<StoryPrinter>();
            storyPrinter.Speaker = speaker;
            storyPrinter.Message = message;
            Btn(dialogue.transform, "return", L("Về bộ sưu tập", "Gallery"), 37, 175, 278, 56, ReturnToGallery, Plum);
            var advance = Btn(dialogue.transform, "advance", L("Tiếp tục  >>", "Next  >>"), 1013, 175, 273, 56, AdvanceStory, Teal);
            nextLabel = advance.GetComponentInChildren<Text>();
            Btn(dialogue.transform, "readLine", "", 24, 49, 1276, 120, AdvanceStory, "00000000", 20, true);
            PlayBeat();
        }

        private void PlayBeat()
        {
            string key = StoryMotions[ending, beat];
            string pose = key == "DesktopQChan" ? "Qchan_Cam_Char_Tear" : null;
            PlayMotion(storyActor, key, pose);
            var rect = storyActor.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(970, 570);
            if (key == "Qchan_Listening" || key == "DesktopQChan" || key.StartsWith("InGame"))
            {
                rect.sizeDelta = new Vector2(1540, 866);
                rect.anchoredPosition = new Vector2(0, 182);
            }
            if (beat == 0 && ending < 2) Signal(.16f);
            else Effect(SoundID.Game.Fukidashi);
            string speaker = beat < 2 ? "Qtie" : ending == 1 ? L("Qtie của ngày mai", "Tomorrow's Qtie") : "YunYun";
            storyPrinter.Print("> " + speaker, lines[beat]);
            if (beat == lines.Length - 1)
                nextLabel.text = L("Khép lại", "Finish");
        }

        private void AdvanceStory()
        {
            if (!storyPrinter.TryNext()) return;
            if (++beat == lines.Length) ReturnToGallery();
            else PlayBeat();
        }

        private void ReturnToGallery()
        {
            gallery = true;
            Navigate(Page.Case);
        }
    }
}
