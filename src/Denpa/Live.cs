using App;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private bool broadcasting, answered;
        private float until;
        private int round, hits, tips, audience, request, streak;
        private Text ticker, prompt, reaction, total;
        private Image timeBar;
        private readonly string[] handles = { "cat.exe", "no_signal", "LANlord", "zzz404", "lag_999", "qtie_alt", "ghost_in_chat", "rice.exe", "mod_0", "anon666" };

        private string Ask(int i)
        {
            switch (i)
            {
                case 0: return L("Thả tim cho tui với!", "Send me a heart!");
                case 1: return L("Cà khịa thằng vừa bảo mạng lag đi!", "Roast the guy blaming lag!");
                case 2: return L("Hát cho cả xóm thức đi bà!", "Sing and wake everyone up!");
                case 3: return L("Tui vừa thi trượt. Xin cái tim được không?", "Failed my exam. Can I have a heart?");
                case 4: return L("Cà khịa cái webcam coi!", "Roast that webcam!");
                case 5: return L("Hát đi, khỏi cần đúng tông!", "Sing! Off-key is fine!");
                case 6: return L("Một tim thôi là tui đi ngủ!", "One heart and I'll go to bed!");
                case 7: return L("Cà khịa tui đi. Tui chịu được.", "Roast me. I can take it.");
                default: return L("Hát bài về cục modem đi!", "Sing the router song!");
            }
        }

        private void Live()
        {
            if (!broadcasting)
            {
                Heading(L("Phòng live của Qtie", "Qtie's stream"),
                    L("10 yêu cầu giả lập. Đáp đúng liên tiếp để nhận thêm DP trong game.", "10 simulated requests. Chain correct answers for extra in-game tips."));
                Label(panel, L("Khán giả chờ", "Waiting room") + "     " + (12 + data.followers / 3 + data.heat), 31, 152, 890, 54, 26, Pink);
                Label(panel, L("Kỷ lục", "Best") + "    " + data.bestLive + "/10      •      " + data.streams + L(" buổi live", " streams"), 31, 218, 900, 53, 23, Mint);
                Label(panel, L("Mỗi lượt có 3 giây. Bấm Tim, Cà khịa hoặc Hát theo lời chat. Mỗi câu đúng kéo thêm 12 fan. Đủ 10 lượt mới nhận tiền.", "You get 3 seconds per request. Choose Heart, Roast or Sing to match chat. Each hit attracts 12 fans. Finish all 10 rounds to collect tips."), 31, 294, 894, 139, 22);
                Btn(panel, "goLive", L("BẬT LIVE", "GO LIVE"), 28, 489, 916, 94, () =>
                {
                    round = hits = tips = streak = 0;
                    audience = 12 + data.followers / 3 + data.heat;
                    broadcasting = true;
                    speech = L("Lần này nhớ bật mic. Lần trước mày hát câm suốt 20 phút.", "Turn the mic on this time. Last time you mimed for 20 minutes.");
                    Draw();
                    NextRequest();
                }, Rose, 26);
                return;
            }
            Heading("ON AIR    /    Qtie", L("Mỗi tin chỉ trả lời được một lần. Cố lên đồ mõm!", "One reply per message. Make it count!"));
            ticker = Label(panel, "", 28, 138, 914, 50, 23, Pink);
            prompt = Label(panel, "", 28, 198, 914, 92, 28);
            Box(panel, 28, 307, 914, 10, Ink);
            timeBar = Box(panel, 28, 307, 914, 10, Mint);
            reaction = Label(panel, "", 28, 334, 914, 78, 21, Gold);
            string[] answers = { L("Tim", "Heart"), L("Cà khịa", "Roast"), L("Hát", "Sing") };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Btn(panel, "send" + index, answers[index], 28 + 309 * i, 436, 297, 77, () => Respond(index), i == 0 ? Rose : i == 1 ? Accent : Teal, 24);
            }
            total = Label(panel, "", 28, 534, 914, 61, 22, Mint);
        }

        private void NextRequest()
        {
            answered = false;
            webcam.SetHand("Qchan_Cam_Hand_Stop");
            webcam.SetBody(QChanWebCameraBodyType.Qchan_Cam_Char_LipSync_positive_n);
            int line = (round * 5 + data.streams * 7 + data.hour) % 9;
            request = line % 3;
            until = Time.unscaledTime + 3;
            ticker.text = "LIVE    " + (round + 1) + "/10      •      " + (audience + hits * 12) + L(" đang xem", " watching");
            prompt.text = "@" + handles[round] + "     " + Ask(line);
            reaction.text = "";
            LiveTotal();
        }

        private void LiveTotal()
        {
            total.text = hits + "/10      •      x" + streak + "      •      " + (tips + hits * Profile.Count(data.equipped)) + " DP";
        }

        private void Respond(int index)
        {
            if (answered || !broadcasting) return;
            answered = true;
            if (index == request && Time.unscaledTime <= until)
            {
                hits++;
                streak++;
                int tip = 5 + streak * 2;
                tips += tip;
                Celebrate();
                reaction.text = "@" + handles[round] + L(" vừa bo ", " tipped ") + tip + L(" DP!   Chuẩn bài!", " DP!   Nailed it!");
                Effect(SoundID.Game.Perfect);
                CameraReaction(true, streak == 1 || streak % 5 == 0);
            }
            else
            {
                streak = 0;
                CameraReaction(false, true);
                Signal(.13f);
                reaction.text = index < 0 ? L("Khán giả đợi mốc mồm rồi.", "Chat got tired of waiting.") :
                    L("Sai sóng rồi má. Chat thả nguyên rổ dấu hỏi.", "Wrong vibe. Chat is spamming question marks.");
            }
            LiveTotal();
            until = Time.unscaledTime + .85f;
        }

        private void UpdateLive()
        {
            timeBar.rectTransform.sizeDelta = new Vector2(914 * Mathf.Clamp01((until - Time.unscaledTime) / (answered ? .85f : 3)), 10);
            if (Time.unscaledTime < until) return;
            if (!answered) { Respond(-1); return; }
            if (++round < 10) { NextRequest(); return; }
            broadcasting = false;
            int paid = data.FinishLive(hits, tips);
            Commit(L("Chốt live! ", "Stream ended! ") + hits + "/10   +" + paid + " DP   +" + (hits * 12) + " fan");
        }
    }
}
