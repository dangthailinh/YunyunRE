using System;
using System.Collections.Generic;
using App;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private Image pet;
        private RectTransform petSpot;
        private SpriteAnimationData.SpriteSet frames;
        private SpriteAnimation actor;
        private QChanWebCamera webcam;
        private string reactionMotion;
        private float reactionUntil;
        private bool roomLoaded;
        private readonly Dictionary<string, SpriteAnimationData> motions = new Dictionary<string, SpriteAnimationData>();
        private readonly string[] decorArt = { "DokiDoki5", "Charisma4", "YunYun5",
            "Keyboard/Keyboard_Gold_Icon", "DokiDoki2", "Keyboard/Keyboard_SF_Icon" };

        private string DecorName(int item)
        {
            switch (item)
            {
                case 0: return L("Tim neon", "Neon heart");
                case 1: return L("Bùa câu fame", "Clout charm");
                case 2: return L("Huy hiệu sóng", "Signal pin");
                case 3: return L("Phím đại gia", "Gold keys");
                case 4: return L("Tem rung rinh", "Crush sticker");
                default: return L("Phím vũ trụ", "Space keys");
            }
        }

        private void DrawRoom()
        {
            var room = Graphic(screen, "title_chara_frame", 36, 100, 464, 746).rectTransform;
            Label(room, page == Page.Live || page == Page.Forum ? "Q-chan  /  " + (page == Page.Live ? "LIVE" : "666ch") : "YunYun  /  " +
                (data.Night ? L("Cú đêm", "Night owl") : L("Ca ngày", "Day shift")), 17, 0, 397, 48, 22, Pink);
            var frame = Node(room, "Room", 3, 48, 458, 273);
            frame.gameObject.AddComponent<RectMask2D>();
            Graphic(frame, "WebCamBG", -15, 0, 488, 273);
            Box(frame, 0, 0, 458, 273, data.Night ? "21145154" : "FFA4B520");
            petSpot = Btn(frame, "pet", "", 0, 0, 458, 273, Pat, "00000000");
            actor = Actor(petSpot);
            pet = actor.GetComponent<Image>();
            SetMotion(Time.unscaledTime < reactionUntil ? reactionMotion : IdleMotion());
            roomLoaded = pet.sprite != null;
            webcam = null;
            if (page == Page.Live || page == Page.Forum)
            {
                var cameraTemplate = Prefab("UI/UIMAMATalkList").transform.Find("Contents/CharacterRoot/WebCamera");
                var cameraRoot = (RectTransform)Instantiate(cameraTemplate, frame, false);
                cameraRoot.anchorMin = cameraRoot.anchorMax = cameraRoot.pivot = new Vector2(.5f,.5f);
                cameraRoot.anchoredPosition = new Vector2(0, 14);
                cameraRoot.localScale = Vector3.one * .61f;
                webcam = cameraRoot.GetComponent<QChanWebCamera>();
                foreach (var img in cameraRoot.GetComponentsInChildren<Image>(true)) img.raycastTarget = false;
                cameraRoot.gameObject.SetActive(true);
                webcam.SetBody(QChanWebCameraBodyType.Qchan_Cam_Char_LipSync_positive_n);
                webcam.SetHand(page == Page.Forum ? "Qchan_Cam_Hand_Typing" : "Qchan_Cam_Hand_Stop");
                petSpot.SetAsLastSibling();
                petSpot.localScale = Vector3.one * .43f;
                petSpot.anchoredPosition = new Vector2(6, -46);
            }
            for (int i = 0; i < decorArt.Length; i++)
            {
                if (!Profile.Has(data.equipped, i)) continue;
                var decal = Box(frame, i < 3 ? 8 : 384, 12 + i % 3 * 85, 65, 65, White);
                decal.sprite = Resources.Load<Sprite>("Sprites/" + decorArt[i]);
                decal.preserveAspect = true;
            }
            if (webcam) room.GetComponentInChildren<Text>().transform.SetAsLastSibling();
            Graphic(room, "title_message_frame", 8, 327, 447, 113);
            string talk = speech ?? IdleLine();
            Label(room, talk, 21, 330, 418, 105, 20);
            Label(room, L("Thân ", "Bond ") + data.bond, 20, 437, 198, 36, 18, Pink);
            Label(room, "Drama " + data.heat, 240, 437, 198, 36, 18, Gold);
            Meter(room, 20, 476, 198, data.bond, Pink);
            Meter(room, 240, 476, 198, data.heat, Gold);
            bool busy = playing || broadcasting || ending >= 0;
            Btn(room, "pat", L("Xoa đầu", "Pat"), 20, 505, 130, 51, busy || !data.CanPat ? null : (Action)Pat, Rose);
            Btn(room, "chat", L("Tám", "Chat"), 161, 505, 130, 51, busy ? null : (Action)Chat, Plum);
            Btn(room, "nap", L("Ngủ 6h", "Nap 6h"), 302, 505, 136, 51, busy ? null : (Action)(() =>
            {
                data.Rest();
                React("TAIL", 2.25f);
                Commit(L("Định chợp mắt 5 phút. Mở mắt ra cái modem đã lên chức ông nội.", "A five-minute nap. My router is a grandpa now."));
            }), Teal);
            var goal = Btn(room, "goal", "", 20, 579, 418, 123, busy ? null : (Action)NextGoal, Ink);
            Label(goal, L("TIẾP THEO   >>", "UP NEXT   >>"), 15, 7, 384, 32, 16, Mint);
            Label(goal, GoalText(), 15, 39, 384, 74, 19);
        }

        private SpriteAnimation Actor(RectTransform parent)
        {
            var template = Prefab("UI/UIYunYunMode").transform.Find("Contents/Root/BG_QCHAN/noise");
            var image = Instantiate(template.GetComponent<Image>(), parent, false);
            image.raycastTarget = false;
            image.useSpriteMesh = true;
            image.preserveAspect = true;
            return image.GetComponent<SpriteAnimation>();
        }

        private SpriteAnimationData Motion(string resource)
        {
            if (!motions.TryGetValue(resource, out var motion) || !motion)
            {
                motion = Resources.Load<SpriteAnimationData>("FlipAnimation/" + resource);
                if (!motion) throw new InvalidOperationException("Missing animation: " + resource);
                motions[resource] = motion;
            }
            return motion;
        }

        private void PlayMotion(SpriteAnimation target, string resource, string pose = null)
        {
            var motion = Motion(resource);
            target.Data = motion;
            target.Play(pose ?? motion.GetNames()[0]);
        }

        private string IdleMotion()
        {
            if (data.Viral && page == Page.Post) return "DEKAI";
            if (page == Page.Room) return "YUKKURI";
            if (page == Page.Case && !gallery) return "HARITSUKI";
            return data.Night ? "FUWAFUWA" : "YURAYURA";
        }

        private void SetMotion(string key)
        {
            var motion = Motion("DesktopYunYun" + key);
            string pose = motion.GetNames()[0];
            if (key == "FUWAFUWA" || key == "YUKKURI")
                pose = key + "_" + (1 + data.bond * 6 / 100);
            frames = motion.GetSpriteSet(pose);
            PlayMotion(actor, "DesktopYunYun" + key, pose);
            // Preserve the original framing for edge poses and crop the wide transparent margins on idle sprites.
            float scale = 1f;
            Vector2 offset = Vector2.zero;
            switch (key)
            {
                case "FUWAFUWA": scale = 1.22f; offset = new Vector2(0, -10); break;
                case "YUKKURI": scale = 1.85f; offset = new Vector2(0, 54); break;
                case "YUBIFURI": offset = new Vector2(65, 0); break;
                case "TAIL": offset = new Vector2(75, 0); break;
            }
            var rect = pet.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(490, 273) * scale;
            rect.anchoredPosition = offset;
        }

        private void React(string motion, float seconds)
        {
            reactionMotion = motion;
            reactionUntil = Time.unscaledTime + seconds;
            if (actor) SetMotion(motion);
        }

        private void Celebrate() => React("YUBIFURI", 1.2f);

        private void AnimateRoom()
        {
            if (!actor) return;
            if (reactionUntil > 0 && Time.unscaledTime >= reactionUntil)
            {
                reactionUntil = 0;
                SetMotion(IdleMotion());
            }
            if (mouth.TryUpdate(out var pose) && actor.Data == Motion("DesktopYunYunFUWAFUWA"))
            {
                var at = actor.Time;
                actor.Play(pose);
                actor.Time = at;
            }
        }

        private string IdleLine()
        {
            if (data.Viral) return L("Ôi địt, bài mày lên top rồi! Vào Đăng bài xem thiên hạ tế ai kìa.", "Holy shit, you're trending! Open Post and see who's getting roasted.");
            if (data.read == 0 && data.hour == 3 && data.posts == 0)
                return L("Ba giờ sáng, Qtie. Cả xóm mất mạng. Riêng cái bàn thờ nhà mày phát Wi-Fi đủ năm vạch.", "3 AM, Qtie. The whole block is offline. Your family altar has five bars of Wi-Fi.");
            if (data.bond >= 75) return L("Tao lưu mật khẩu Wi-Fi rồi. Mày cứ quên đi, còn tao nhớ hộ.", "I saved your Wi-Fi password. It's okay to forget. I'll remember for you.");
            if (data.heat >= 60) return L("Drama nóng đến mức luộc được trứng trên phím Enter rồi đấy.", "We could fry an egg on your Enter key with all this drama.");
            return data.Night ? L("Đêm nay lướt mạng được cộng 25 fan mỗi bài. Mai dậy thì cộng hai cái quầng thâm.", "Night posts earn 25 extra fans. You'll also earn matching eye bags.")
                : L("Trời sáng rồi. Đứa nào bật flash ngoài cửa sổ thế?", "It's daylight. Who turned on the flash outside?");
        }

        private void Pat()
        {
            if (playing || broadcasting || ending >= 0) return;
            React("HARITSUKI", 1.6f);
            if (!data.CanPat)
            {
                speech = L("Ê, đầu tao chứ có phải màn cảm ứng đâu. Chờ đồng hồ nhảy giờ đi!", "That's my head, not a touchscreen. Wait for the next hour!");
                Draw();
                return;
            }
            data.Pat();
            Commit(L("Ừm… gãi bên trái tí. Đứa nào bảo tao thích thì… ừ đấy, thích vãi.", "A little to the left… Who said I liked it? Fine. I bloody love it."));
        }

        private void Chat()
        {
            string[] lines = {
                L("Tao hỏi cục mạng có yêu tao không. Nó nháy đèn đỏ. Cờ đỏ biết phát sóng luôn.", "I asked the router if it loved me. Red light. Even my red flags have Wi-Fi."),
                L("Muốn bóc phốt thì ghép hai mẩu cùng ký hiệu trong Hồ sơ. Nhớ vào 666ch hóng trước.", "Pair two clues with the same tag in Cases. Reply on 666ch first."),
                L("Ba ô cùng chủ đề dễ lên xu hướng lắm. Thuật toán bảo thế. Thuật toán là tao.", "Match all three post themes to trend. The algorithm says so. I'm the algorithm."),
                L("Có đứa donate 10 DP bảo tao đi ngủ. Mày đưa đây tao ngủ cho nó xem.", "Someone tipped 10 DP to send me to bed. Pay up and I'll do it."),
                L("Mày trang trí phòng đi. Thêm một món là thêm một DP mỗi lần đáp đúng lúc live.", "Each room decoration earns one extra DP for every good live reply."),
                L("Đôi khi tao chỉ cần mày ngồi đây. Ờ, mày mà chụp màn hình là tao chối.", "Sometimes I just want you here. Screenshot this and I'll deny it.")
            };
            string line = lines[data.chats++ % lines.Length];
            data.hour++;
            data.bond = Math.Min(100, data.bond + 3);
            Commit(line);
            SpeakYunYun(data.chats % 2 == 0 ? "SYSTEM_YUN-0190" : "SYSTEM_YUN-0180");
        }

        private void Shop()
        {
            Heading(L("Căn phòng phát sóng", "Broadcast bedroom"),
                L("Mỗi món trưng bày cộng 1 DP mỗi câu live đúng và 1 điểm thân khi xoa đầu.", "Each displayed item adds 1 DP per live hit and 1 bond per pat."));
            for (int i = 0; i < 6; i++)
            {
                int n = i;
                int x = 27 + (i % 3) * 310, y = 140 + i / 3 * 231;
                bool shown = Profile.Has(data.equipped, i), bought = Profile.Has(data.owned, i);
                var card = Graphic(panel, "card_info_frame", x, y, 294, 215).rectTransform;
                if (shown) Graphic(card, "sns_clear_icon", 241, 12, 40, 40, true);
                var art = Box(card, 80, 9, 134, 98, White);
                art.sprite = Resources.Load<Sprite>("Sprites/" + decorArt[i]);
                art.preserveAspect = true;
                Label(card, DecorName(i), 8, 107, 278, 45, 20, White, TextAnchor.MiddleCenter);
                string price = bought ? (shown ? L("Cất đi", "Store") : L("Trưng bày", "Display")) :
                    L("Mua  ", "Buy  ") + Profile.Cost(i) + " DP";
                Btn(card, "buy" + i, price, 14, 154, 266, 48,
                    !bought && data.credits < Profile.Cost(i) ? null : (Action)(() => { data.Decorate(n); Celebrate(); Commit(); }),
                    shown ? Surface : Teal);
            }
        }
    }
}
