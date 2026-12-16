using App;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private readonly List<int> history = new List<int> { -1 };
        private int cursor, thread = -1, draft, rolls;
        private readonly string[] domains = { "wifi.altar", "idol.cam", "dream.bin", "isp.rip", "cache.live", "qtie.local" };
        private readonly string[] tags = { "2.4G", "REC", "ZZZ" };

        private string Headline(int n)
        {
            switch (n)
            {
                case 0: return L("Cả xóm mất mạng, bát hương vẫn phát Wi-Fi", "Blackout on the block. Incense burner still online");
                case 1: return L("Idol xin nghỉ ốm, webcam tự mở live", "Idol calls in sick. Webcam goes live on its own");
                case 2: return L("Chợ đêm rao bán giấc mơ của Qtie", "Night market lists Qtie's dreams for sale");
                case 3: return L("Nhà mạng thu phí cúng gia hạn đường truyền", "ISP takes incense as payment for broadband");
                case 4: return L("Fan cứng donate từ… ngày mai", "Top fan sends a tip from… tomorrow");
                default: return L("Thùng rác có thư mục mang tên mình", "A folder in the trash has my name on it");
            }
        }

        private string Article(int n)
        {
            switch (n)
            {
                case 0: return L("03:00. Đèn modem tắt ngóm, cả xóm gõ cửa chửi ầm. Qtie cắm thử ba nén nhang. Điện thoại báo đã kết nối với mạng ONG_BA_2.4G.\n\nGợi ý mật khẩu ghi “Ngày giỗ tao”. Căng vãi. Trong nhà đéo ai nhớ.",
                    "03:00. The router dies. Neighbours bang on the door. Qtie lights three incense sticks. A phone connects to ANCESTORS_2.4G.\n\nPassword hint: “The day I died.” Shit. Nobody remembers.");
                case 1: return L("Yunyun trùm chăn ngủ. Trên live, một Yunyun khác cười toe, đọc tên từng đứa donate. Qtie lấy tất bịt cam.\n\nCon trên màn hình chun mũi. “Mẹ, giặt đi mày.”",
                    "Yunyun is asleep. On stream, another Yunyun grins and reads every donor's name. Qtie puts a sock over the lens.\n\nThe one on screen wrinkles her nose. “Wash that damn thing.”");
                case 2: return L("Gian số 404 bán đúng cái mơ hôm qua của Qtie. Có cả đoạn đi thi quên mặc quần. Người bán cho xem thử 15 giây.\n\nTệ nhất là có sáu đứa bấm mua. Một đứa để lại đánh giá “thiếu phần hai”.",
                    "Stall 404 is selling Qtie's dream about turning up to an exam without pants. It even has a 15-second preview.\n\nSix buyers. One review: “Where's part two?”");
                case 3: return L("Tổng đài bảo đọc số hợp đồng. Qtie đọc địa chỉ MAC in dưới chân bát hương. Đầu dây bên kia im phăng phắc.\n\n“Dạ, gói âm dương nhà mình hết hạn. Gia hạn bằng ba nén, tặng kèm một đĩa xôi.”",
                    "Support asks for an account number. Qtie reads the MAC address under the incense burner. Silence.\n\n“Your afterlife plan expired. Three incense sticks renew it. Sticky rice included.”");
                case 4: return L("Bản ghi cũ có một dòng chat đóng dấu ngày mai. Nó donate 66 DP, nhắn đúng câu “Giặt đi mày”.\n\nQtie mở lịch sử. Mỗi lần phát lại, tiền về sớm thêm một phút. Cái tất thì vẫn thối.",
                    "An archived chat is stamped tomorrow. A 66 DP tip says “Wash that damn thing.”\n\nEach replay makes the tip arrive a minute earlier. The sock still stinks.");
                default: return L("Trong thùng rác có Q_TIE/NGU_NGON.wav. Mở ra toàn tiếng quạt máy với tiếng Yunyun đếm cừu. Mỗi lần Qtie thức, file lại dài thêm.\n\nCuối file, ai đó thì thầm “Cho tao xin lại giấc ngủ của tao.”",
                    "In the trash is Q_TIE/SLEEP.wav. Fan noise and Yunyun counting sheep. Every waking hour adds to the file.\n\nAt the end someone whispers, “Can I have my sleep back?”");
            }
        }

        private void GoWeb(int index)
        {
            if (history[cursor] != index)
            {
                history.RemoveRange(cursor + 1, history.Count - cursor - 1);
                history.Add(index);
                if (history.Count > 40) history.RemoveAt(0);
                cursor = history.Count - 1;
            }
            if (index >= 0) data.Visit(index);
        }

        private void Web()
        {
            int n = history[cursor];
            Btn(panel, "back", "<", 26, 22, 54, 49, cursor == 0 ? null : (Action)(() => { cursor--; Draw(); }));
            Btn(panel, "forward", ">", 87, 22, 54, 49, cursor == history.Count - 1 ? null : (Action)(() => { cursor++; Draw(); }));
            Btn(panel, "home", "WWW", 148, 22, 90, 49, () => { GoWeb(-1); Draw(); }, Plum);
            Box(panel, 248, 22, 511, 49, Ink);
            string address = n == -1 ? "denpa://net/03AM" : n == -2 ? "denpa://stars" : "denpa://" + domains[n] + "/03";
            Label(panel, address, 264, 22, 484, 49, 20, Mint);
            Btn(panel, "stars", L("Đã lưu  ", "Saved  ") + Profile.Count(data.stars), 769, 22, 176, 49, () => { GoWeb(-2); Draw(); }, Plum);
            if (n < 0)
            {
                Label(panel, n == -1 ? L("Báo lá cải lúc 3 giờ sáng", "The 3 AM tabloids") : L("Dấu trang", "Bookmarks"), 28, 86, 900, 60, 31);
                if (n == -2 && data.stars == 0) Label(panel, L("Mở một bài rồi bấm Lưu trang.", "Open a story and choose Bookmark."), 30, 210, 890, 58, 22, Lilac);
                int row = 0;
                for (int i = 0; i < 6; i++)
                {
                    if (n == -2 && !Profile.Has(data.stars, i)) continue;
                    int article = i;
                    var link = Btn(panel, "article" + article, "", 26, 158 + 74 * row++, 919, 64, () =>
                    {
                        GoWeb(article);
                        Commit();
                    });
                    bool seen = Profile.Has(data.read, i);
                    Label(link, tags[i % 3], 16, 0, 79, 62, 18, Mint);
                    Label(link, Headline(i), 109, 0, 688, 62, 21);
                    Label(link, seen ? L("Đã đọc", "Seen") : "+8 DP", 805, 0, 96, 62, 17, seen ? Lilac : Gold, TextAnchor.MiddleRight);
                }
                return;
            }
            Label(panel, Headline(n), 28, 100, 910, 89, 31);
            Label(panel, domains[n] + "    //    " + tags[n % 3] + L("   •   Đã nhặt manh mối", "   •   Evidence collected"), 28, 191, 900, 40, 19, Mint);
            Label(panel, Article(n), 28, 239, 909, 249, 23);
            Btn(panel, "bookmark", Profile.Has(data.stars, n) ? L("Bỏ lưu", "Unpin") : L("Lưu trang", "Bookmark"), 28, 535, 266, 61,
                () => { data.stars ^= 1 << n; Commit(); }, Plum);
            Btn(panel, "pair", L("Bài liên quan", "Related story"), 307, 535, 287, 61, () => { GoWeb((n + 3) % 6); Commit(); }, Teal);
            Btn(panel, "discuss", L("Hóng trên 666ch  >>", "Open 666ch  >>"), 608, 535, 335, 61, () => OpenThread(n % 3), Rose);
        }

        private void OpenThread(int n) { thread = n; Navigate(Page.Forum); }

        private string Topic(int n)
        {
            if (n == 0) return L("Modem hay bàn thờ?", "Router or altar?");
            return n == 1 ? L("Đứa nào đang live?", "Who's on camera?") : L("Ai trộm giấc ngủ?", "Who stole my sleep?");
        }

        private string ReplyText(int n, bool spice)
        {
            if (n == 0) return spice ? L("Cúng mẹ cái cục phát đi.", "Worship the damn box.") : L("Soi số dưới bát hương.", "Check the burner's ID.");
            if (n == 1) return spice ? L("Cam còn chăm hơn idol.", "Cam works harder than her.") : L("Tua lại đoạn donate.", "Rewind the tip.");
            return spice ? L("Bán luôn cái nết tao đi.", "Sell my attitude too.") : L("Khôi phục file ghi âm.", "Restore the recording.");
        }

        private void Forum()
        {
            Heading(thread < 0 ? "666ch  /  " + L("Bàn tán ẩn danh", "Anonymous board") : Topic(thread),
                L("Mỗi thớt chốt một bình luận. Cà khịa tăng drama, điều tra tăng thân.", "One reply per thread. Roast for heat or investigate for bond."));
            if (thread < 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    int n = i;
                    var row = Btn(panel, "thread" + i, "", 27, 148 + 150 * i, 918, 131, () => OpenThread(n));
                    Label(row, "#" + tags[i] + "    " + Topic(i), 20, 10, 880, 50, 25, Mint);
                    Label(row, Profile.Has(data.replies, n) ? "Qtie  >  " + ReplyText(n, Profile.Has(data.trolls, n)) : Headline(i), 20, 64, 880, 43, 20);
                }
                return;
            }
            int t = thread;
            string[] first = { L("Cắm dây LAN vào đâu để ông bà phù hộ aim?", "Where do I plug LAN in for ancestral aim assist?"),
                L("Tao đang xem live. Sao camera vừa chớp mắt?", "I'm watching. Why did the webcam just blink?"),
                L("Mua giấc mơ kia xong tao buồn ngủ hộ chủ shop.", "Bought the dream. Now I'm sleepy on the seller's behalf.") };
            string[] second = { L("Thử ping cụ tổ đi. Gõ ba cái lên mặt bàn.", "Ping the ancestors. Knock on the desk three times."),
                L("Soi timestamp kìa. Nó vừa cảm ơn một đứa chưa donate.", "Check the time. She thanked a donor before the tip."),
                L("Mở file .wav coi. Tao nghe tiếng quạt phòng tao.", "Try that .wav. I can hear my own fan.") };
            Label(panel, "anon_404      03:01", 30, 136, 890, 37, 17, Pink);
            Label(panel, first[t], 30, 173, 890, 61, 22);
            Label(panel, "no_signal      03:03", 30, 242, 890, 37, 17, Mint);
            Label(panel, second[t], 30, 279, 890, 61, 22);
            if (!Profile.Has(data.replies, t))
            {
                for (int i = 0; i < 2; i++)
                {
                    bool spicy = i == 0;
                    Btn(panel, "reply" + i, ReplyText(t, spicy) + (spicy ? "    +75 fan" : "    +35 fan"), 28, 358 + i * 77, 914, 63,
                        () => { data.Reply(t, spicy); Commit(); CameraReaction(!spicy, true); }, spicy ? Rose : Teal, 21);
                }
            }
            else
            {
                bool troll = Profile.Has(data.trolls, t);
                Label(panel, "Qtie  >  " + ReplyText(t, troll), 28, 351, 910, 60, 23, Gold);
                Label(panel, troll ? L("anon_404  >  Mồm mày ác quá. Tao cap rồi, mai lên phường nhé.", "anon_404  >  Savage. I've got receipts. See you in court.") :
                    L("no_signal  >  Chốt! Ghép hai bằng chứng trong Hồ sơ xem nào.", "no_signal  >  Now match both clues in Cases."), 28, 418, 910, 76);
            }
            Btn(panel, "board", "<<  666ch", 28, 537, 281, 60, () => OpenThread(-1));
            Btn(panel, "source", L("Đọc nguồn", "Read source"), 322, 537, 280, 60, () => { GoWeb(t); Save(); Navigate(Page.Web); }, Plum);
            Btn(panel, "case", L("Hồ sơ  >>", "Cases  >>"), 615, 537, 328, 60, () => { gallery = false; Navigate(Page.Case); }, Accent);
        }

        private string Phrase(int part, int index)
        {
            string[][] words = vi ? new[] {
                new[] {"Cục modem nhà tao", "Con webcam mất nết", "Cái gối ôm", "Ông tổ Wi-Fi", "Đứa donate ẩn danh", "Con ma thiếu ngủ"},
                new[] {"vừa độ kiếp", "đang múa quạt", "rao bán giấc mơ", "đòi thu tiền nhang", "lộ clip khóc nhè", "đếm cừu thuê"},
                new[] {"trên bàn thờ.", "ngay giữa buổi live.", "lúc tao ngủ gật.", "vì đứt cáp quang.", "để xin đúng 1 DP.", "trong thùng rác máy tao."}
            } : new[] {
                new[] {"My router", "That shameless webcam", "My body pillow", "The god of Wi-Fi", "An anonymous donor", "A sleepless ghost"},
                new[] {"ascended", "did a fan dance", "sold dreams", "charged for incense", "cried on camera", "counted sheep for hire"},
                new[] {"on the altar.", "mid-stream.", "as I nodded off.", "over a cut cable.", "for a single DP.", "inside my recycle bin."}
            };
            return words[part][index];
        }

        private string Sentence(int code) => Phrase(0, code / 36) + " " + Phrase(1, code / 6 % 6) + " " + Phrase(2, code % 6);

        private void Compose()
        {
            if (data.Viral)
            {
                Heading(L("Cháy mẹ nó bảng tin!", "Your feed is on fire!"), "Qtie    +" + data.lastTip + " fan");
                Label(panel, Sentence(data.latest), 28, 143, 912, 102, 28, White);
                string[] alerts = { L("Nhà mạng đòi mày đính chính. Cả xóm đang bê modem ra miếu.", "Your ISP wants a correction. The neighbours are taking routers to shrines."),
                    L("Hội fan đào lại clip mày lấy tất bịt cam. Cả lũ yêu cầu bán đấu giá cái tất.", "Fans dug up that sock clip. Now they want an auction."),
                    L("Có đứa nhận bản quyền giấc mơ của mày. Bằng chứng là… nó ngủ trước.", "Someone claimed copyright on your dream. Their proof? They fell asleep first.") };
                Label(panel, alerts[data.pending - 1], 28, 261, 916, 121, 23, Pink);
                Btn(panel, "flame", L("Đổ thêm dầu   /   +125 fan   +35 drama", "Stir the pot   /   +125 fans   +35 heat"), 28, 420, 914, 72, () => Resolve(true), Rose);
                Btn(panel, "calm", L("Đăng đính chính   /   +40 DP   +12 thân", "Post a correction   /   +40 DP   +12 bond"), 28, 516, 914, 72, () => Resolve(false), Teal);
                return;
            }
            Heading(L("Xưởng văn mẫu mất nết", "Shitpost studio"), L("Đổi từng vế. Ba nhãn trùng nhau cộng 120 fan.", "Swap the phrases. Three matching tags add 120 fans."));
            int[] steps = { 36, 6, 1 };
            for (int i = 0; i < 3; i++)
            {
                int step = steps[i], n = draft / step % 6, y = 137 + i * 73;
                Btn(panel, "prev" + i, "<", 28, y, 62, 60, () => { draft += (n == 0 ? 5 : -1) * step; Draw(); }, Plum);
                Label(panel, tags[n % 3], 110, y, 90, 60, 18, Mint);
                Label(panel, Phrase(i, n), 205, y, 646, 60, 23);
                Btn(panel, "next" + i, ">", 880, y, 62, 60, () => { draft += (n == 5 ? -5 : 1) * step; Draw(); }, Plum);
            }
            bool duplicate = draft == data.latest || draft == data.previous;
            Btn(panel, "roll", L("Trộn câu", "Shuffle"), 28, 372, 291, 66, () =>
            {
                do { rolls = (rolls + 73) % 216; } while (rolls == draft || rolls == data.latest || rolls == data.previous);
                draft = rolls; Draw();
            }, Accent);
            Btn(panel, "publish", duplicate ? L("Trùng bài gần đây", "Recent duplicate") : L("ĐĂNG   +", "POST   +") + data.Reach(draft) + " fan",
                334, 372, 608, 66, duplicate ? null : (Action)(() => { data.Publish(draft); Commit(); Effect(SoundID.Game.PostResponse); Signal(.19f); }), Rose);
            if (data.latest >= 0)
            {
                Label(panel, "Qtie  /  " + data.posts + (data.lastAction == 1 ? L("    •    Đã châm lửa", "    •    Flaming") : L("    •    Đã đính chính", "    •    Corrected")), 28, 461, 913, 41, 18, Pink);
                Label(panel, Sentence(data.latest), 28, 505, 913, 83, 21);
            }
            else Label(panel, L("Bài đầu tiên của mày sẽ nằm ở đây. Nghĩ kỹ… thôi khỏi.", "Your first post goes here. Think twice… actually, don't."), 28, 471, 915, 92, 21, Lilac);
        }

        private void Resolve(bool flame)
        {
            data.Resolve(flame);
            React(flame ? "DEKAI" : "YUBIFURI", 1.65f);
            Effect(SoundID.Game.BuzzResult);
            Commit(flame ? L("Đội chữa cháy vào bình luận rồi. Đứa nào cũng xách can xăng.", "The fire brigade arrived. Everyone brought gasoline.") :
                L("Mày đính chính xong chúng nó khen mày trưởng thành. Cười ỉa.", "You posted a correction and now they think you're mature. Hilarious."));
        }
    }
}
