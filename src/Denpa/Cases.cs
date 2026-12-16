using System;
using UnityEngine;

namespace Denpa
{
    public sealed partial class Entry
    {
        private int clue = -1, ending = -1;
        private bool gallery;
        private string GoalText()
        {
            if (data.Viral) return L("Dập drama trong Đăng bài.", "Handle the fallout in Post.");
            for (int n = 0; n < 3; n++)
            {
                if (Profile.Has(data.endings, n)) continue;
                if (!Profile.Has(data.solved, n))
                {
                    if (!Profile.Has(data.read, n) || !Profile.Has(data.read, n + 3))
                        return L("Đọc cả hai tin mang nhãn ", "Read both stories tagged ") + tags[n] + ".";
                    if (!Profile.Has(data.replies, n)) return L("Trả lời thớt ", "Reply in thread ") + tags[n] + ".";
                    return L("Ghép hai mẩu ", "Pair both ") + tags[n] + L(" trong Hồ sơ.", " clues in Cases.");
                }
                if (data.Unlocked(n)) return L("Mở kết mới trong bộ sưu tập!", "See your new ending!");
                if (n == 0) return data.posts == 0 ? L("Đăng bài đầu tiên.", "Publish your first post.") :
                    L("Đạt 65.000 điểm ở Overload.", "Score 65,000 in Overload.");
                if (n == 1) return data.bestLive < 6 ? L("Đáp đúng 6 câu trong một buổi live.", "Hit 6 requests in one stream.") : L("Đăng bài để đủ 500 fan.", "Post to reach 500 fans.");
                return Profile.Count(data.equipped) < 3 ? L("Trưng bày 3 món trong phòng.", "Display 3 items in your room.") : L("Tám và xoa đầu đến 75 thân.", "Chat and pat to reach 75 bond.");
            }
            if (data.Clears < 3) return L("Phá đảo cả ba bản Overload.", "Clear all three Overload tracks.");
            return data.endings == 15 ? L("Đã đủ 4 kết! Xem lại ký ức.", "All 4 unlocked! Replay a memory.") : L("Đón bình minh. Mở kết bí mật.", "Meet the dawn. See the secret ending.");
        }

        private void NextGoal()
        {
            if (data.Viral) { Navigate(Page.Post); return; }
            for (int n = 0; n < 3; n++)
            {
                if (Profile.Has(data.endings, n)) continue;
                if (!Profile.Has(data.solved, n))
                {
                    if (!Profile.Has(data.read, n) || !Profile.Has(data.read, n + 3))
                    {
                        GoWeb(Profile.Has(data.read, n) ? n + 3 : n);
                        Save();
                        Navigate(Page.Web);
                    }
                    else if (!Profile.Has(data.replies, n)) OpenThread(n);
                    else { gallery = false; Navigate(Page.Case); }
                    return;
                }
                if (data.Unlocked(n)) { gallery = true; Navigate(Page.Case); return; }
                if (n == 0) Navigate(data.posts == 0 ? Page.Post : Page.Music);
                if (n == 1) Navigate(data.bestLive < 6 ? Page.Live : Page.Post);
                if (n == 2) Navigate(Page.Room);
                return;
            }
            gallery = true;
            Navigate(data.Clears < 3 ? Page.Music : Page.Case);
        }

        private string Solution(int n)
        {
            if (n == 0) return L("Đường truyền chạy bằng nhang. Cả họ đang xài ké!", "Incense-powered broadband. The entire family tree is freeloading!");
            if (n == 1) return L("Người donate là mày của ngày mai, trả tiền để hôm nay mày đi ngủ.", "Tomorrow's you tipped today's you to get some sleep.");
            return L("Giấc mơ bị đồng bộ lên mây mỗi lần mày bấm báo lại.", "Every snooze uploads one dream to the cloud.");
        }

        private void SelectClue(int n)
        {
            if (!Profile.Has(data.read, n)) { GoWeb(n); Save(); Navigate(Page.Web); return; }
            if (clue < 0 || clue == n) { clue = clue == n ? -1 : n; Draw(); return; }
            int a = clue;
            clue = -1;
            if (data.Investigate(a, n))
            {
                Celebrate();
                Commit(Solution(n % 3));
                Effect(App.SoundID.Game.BuzzResult);
            }
            else Commit(a % 3 == n % 3 ? L("Thiếu lời khai. Vào 666ch trả lời thớt cùng nhãn.", "Missing testimony. Reply to the matching thread on 666ch.") :
                L("Ghép thế thì oan cho cái modem quá. Tìm hai nhãn giống nhau.", "Even a router deserves a fair trial. Match the tags."));
        }

        private void Cases()
        {
            if (gallery) { Gallery(); return; }
            Heading(L("Bảng chứng cứ", "Evidence board") + "    " + Profile.Count(data.solved) + "/3",
                L("Trả lời trên 666ch rồi chọn hai tin cùng nhãn để phá án. Thưởng 65 DP mỗi vụ.", "Reply on 666ch. Pair two stories with the same tag. Earn 65 DP per case."));
            for (int i = 0; i < 6; i++)
            {
                int n = i, x = 28 + (i / 3) * 464, y = 141 + (i % 3) * 122;
                bool seen = Profile.Has(data.read, i), solved = Profile.Has(data.solved, i % 3);
                var box = Btn(panel, "clue" + n, "", x, y, 449, 109, () => SelectClue(n),
                    clue == n ? Accent : solved ? Teal : Tile);
                string title = tags[i % 3] + (solved ? L("   /   Đã giải", "   /   Solved") : "   /   " + domains[i]);
                Label(box, title, 17, 7, 418, 31, 16, Mint);
                Label(box, seen ? Headline(i) : L("Mở nguồn tin  >>", "Open source  >>"), 17, 36, 416, 65, 19);
            }
            Btn(panel, "endings", L("Bộ sưu tập kết  >>", "Ending gallery  >>"), 28, 531, 914, 66, () => { gallery = true; Draw(); }, Rose, 22);
        }

        private string EndingName(int n)
        {
            switch (n)
            {
                case 0: return L("MẤT MẠNG LÀ MẤT NƯỚC", "NO SIGNAL, NO NATION");
                case 1: return L("NGƯỜI XEM CUỐI CÙNG", "THE LAST VIEWER");
                case 2: return L("NGỦ ĐI, ĐỒ QUỶ", "SLEEP, YOU GREMLIN");
                default: return L("03:01  /  TRỜI SÁNG", "03:01  /  DAYBREAK");
            }
        }

        private string Requirement(int n)
        {
            if (n == 0) return L("Giải 2.4G, đăng bài, xử lý drama và qua 1 bài nhạc.", "Solve 2.4G, post, settle the drama and clear one track.");
            if (n == 1) return L("Giải REC, đạt 500 fan và đáp đúng 6 câu trong một lần live.", "Solve REC, reach 500 fans and hit six requests in one stream.");
            if (n == 2) return L("Giải ZZZ, đạt 75 thân và trưng bày 3 món.", "Solve ZZZ, reach 75 bond and display 3 items.");
            return L("Xem 3 kết đầu và qua cả 3 bài nhạc.", "View all three endings and clear every track.");
        }

        private void Gallery()
        {
            Heading(L("Bộ sưu tập kết", "Ending gallery") + "   " + Profile.Count(data.endings) + "/4",
                L("Xem kết xong vẫn chơi tiếp được. Mỗi câu chuyện đều có thể xem lại.", "Keep playing after each ending. Every unlocked story can be replayed."));
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                bool viewed = Profile.Has(data.endings, n);
                bool canView = viewed || data.Unlocked(n);
                var card = Btn(panel, "ending" + n, "", 27, 138 + i * 116, 917, 103, canView ? (Action)(() =>
                {
                    StopPresentation();
                    ending = n;
                    data.endings |= 1 << n;
                    Commit();
                }) : null, viewed ? Teal : canView ? Accent : Tile);
                Label(card, canView ? EndingName(n) : "0" + (n + 1) + "    /    ???", 17, 5, 695, 42, 22, canView ? White : Lilac);
                Label(card, Requirement(n), 17, 46, 879, 46, 18);
                Label(card, viewed ? L("Xem lại", "Replay") : canView ? L("Mở kết", "Watch") : L("Khóa", "Locked"), 716, 5, 181, 42, 17, Mint, TextAnchor.MiddleRight);
            }
        }

        private string[] StoryLines()
        {
            string[] endings = {
                L("Ba nén nhang. Bốn phím. Năm vạch sóng.\n\nCả xóm đồng loạt quỳ trước cục modem. Qtie được bầu làm giáo chủ, đặc quyền là từ nay được miễn tiền mạng.\n\nYunyun lật mặt sau tờ hợp đồng. “Đọc dòng bé tí này chưa? Mày bao tiền điện cả xóm.”",
                    "Three sticks of incense. Four keys. Five bars.\n\nThe block kneels before the router. Qtie is named high priest, with free broadband for life.\n\nYunyun turns the contract over. “Seen the fine print? You're paying the entire block's power bill.”"),
                L("Số mắt xem tụt về một. Nick cuối cùng vẫn đều đặn thả tim, dù Qtie đã rút dây mạng.\n\n“Mai mày ổn không?”\n\nTừ ngày mai, Qtie nhắn về: “Ổn. Nhờ tối nay mày chịu tắt live.” Lần đầu tiên, nút kết thúc trông giống một lời hẹn.",
                    "One viewer left. They keep sending hearts long after Qtie pulls the cable.\n\n“Am I okay tomorrow?”\n\nTomorrow's Qtie replies. “Yeah. Because tonight you finally logged off.” For once, ending the stream feels like a promise."),
                L("Qtie kéo file giấc mơ về phòng, gỡ giá tiền rồi nhét nó xuống gối.\n\nYunyun định chửi cái đồ thức khuya. Nghe tiếng thở đều, nó lặng lẽ tháo phím báo lại khỏi bàn phím.\n\nTờ giấy dán trên màn hình ghi đúng một câu. “Mai tao gọi. Hứa đấy.”",
                    "Qtie drags the dream home, peels off its price tag and slips it under the pillow.\n\nYunyun starts to scold the night owl, hears the steady breathing and quietly removes the snooze key.\n\nA note on the screen reads, “I'll wake you tomorrow. Promise.”"),
                L("Đồng hồ mắc kẹt lúc ba giờ sáng cuối cùng cũng nhích thêm một phút.\n\nNgoài cửa sổ, nắng tràn qua đống lon rỗng. Trong loa, Yunyun đếm nhịp. Qtie gõ lại bằng hai ngón tay trên bàn.\n\n“Mất mạng rồi, còn nghe tao không?”\n“Nghe rõ vãi. Mày ngồi ngay cạnh tao mà.”",
                    "The clock stuck at three finally advances a minute.\n\nSunlight spills over a pile of empty cans. Yunyun counts in over the speakers. Qtie taps back with two fingers on the desk.\n\n“We're offline. Can you still hear me?”\n“Loud and clear, idiot. You're right here.”")
            };
            return endings[ending].Split(new[] { "\n\n" }, StringSplitOptions.None);
        }
    }
}
