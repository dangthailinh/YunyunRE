using System;
using App;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private const string Ink = "08051D", Surface = "16132D", Tile = "282343", Plum = "4A367B",
            Pink = "FF86D9", Mint = "64F4D1", Lilac = "C5B5F8", White = "FCF5FF", Gold = "FFD381",
            Rose = "9B337A", Accent = "6844CD", Teal = "176561";

        private static Color Paint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        private static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        private static Image Box(Transform parent, float x, float y, float w, float h, string color)
        {
            var image = Node(parent, "Pixel", x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = Paint(color);
            return image;
        }

        private Text Label(Transform parent, string value, float x, float y, float w, float h,
            int size = 21, string color = White, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = Node(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = Paint(color);
            label.alignment = align;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Math.Min(size, 14);
            label.resizeTextMaxSize = size;
            return label;
        }

        private RectTransform Btn(Transform parent, string id, string title, float x, float y,
            float w, float h, Action onClick, string color = Tile, int size = 20, bool silent = false)
        {
            var tile = Box(parent, x, y, w, h, color);
            tile.name = id;
            if (color != "00000000")
            {
                string frame = "button_frame";
                if (id.StartsWith("article") || id.StartsWith("thread") || id.StartsWith("clue") || id.StartsWith("ending"))
                    frame = color == Tile ? "trend_item_frame" : "trend_item_frame_on";
                else if (id.StartsWith("track") && id != "tracks") frame = color == Teal ? "select_item_on" : "select_item_off";
                else if (id.StartsWith("nav")) frame = color == Accent ? "level_frame_on" : "level_frame_off";
                else if (id == "goal") frame = "title_message_frame";
                tile.sprite = art[frame];
                tile.useSpriteMesh = true;
                tile.color = onClick == null ? Paint("AEA9C6") : Color.white;
            }
            var rect = tile.rectTransform;
            if (onClick != null)
            {
                tile.raycastTarget = true;
                var button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = tile;
                button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                button.gameObject.AddComponent<App.UI.UIHoverChangeSelectable>();
                var palette = button.colors;
                palette.normalColor = Color.white;
                palette.highlightedColor = Paint("FFBFFA");
                palette.selectedColor = Paint("99E7FF");
                palette.pressedColor = Paint("B899E7");
                palette.fadeDuration = .065f;
                button.colors = palette;
                button.onClick.AddListener(() =>
                {
                    if (!tile || !tile.gameObject.activeInHierarchy) return;
                    if (!silent && !qa) (sound ?? menuOwner?.Sound)?.Play(id.StartsWith("nav") ? SoundID.UI.Tab : SoundID.UI.Select);
                    onClick();
                });

            }
            if (title.Length > 0)
                Label(rect, title, 6, 0, w - 12, h - 2, size, onClick == null ? Lilac : color == Rose ? Pink : color == Teal ? Mint : White, TextAnchor.MiddleCenter);
            return rect;
        }

        private RectTransform Window(Transform parent, string title, float x, float y, float width, float height)
        {
            var frame = Graphic(parent, "list_common_frame", x, y, width, height);
            frame.type = Image.Type.Sliced;
            Label(frame.transform, title, 22, 0, width - 114, 54, 22, Mint);
            return Node(frame.transform, "Contents", 2, 58, width - 4, height - 60);
        }

        private static void Meter(Transform parent, int x, int y, int width, int value, string color)
        {
            Box(parent, x, y, width, 7, Ink);
            Box(parent, x, y, width * Mathf.Clamp01(value / 100f), 7, color);
        }

        private void Heading(string title, string hint)
        {
            Label(panel, title, 26, 12, 920, 52, 31, Mint);
            Label(panel, hint, 28, 65, 914, 44, 19, Lilac);
            Box(panel, 28, 118, 914, 2, Plum);
        }

        private void Draw()
        {
            ClearScreen();
            screen = Node(stage, "Signal", 0, 0, 1536, 864);
            if (ending >= 0)
            {
                EndingPage();
                FocusPage();
                return;
            }
            var bar = Graphic(screen, "title_message_frame", 36, 22, 1464, 68);
            Label(bar.transform, "DENPA.EXE", 26, 4, 220, 60, 29, Pink);
            Label(bar.transform, L("NGÀY ", "DAY ") + data.Day + "    " + data.Clock, 254, 4, 224, 60, 23, Mint);
            Graphic(bar.transform, "QchanProf", 502, 13, 42, 42, true);
            Label(bar.transform, data.followers.ToString("N0") + L(" fan", " fans"), 560, 4, 219, 60, 23);
            Label(bar.transform, data.credits.ToString("N0") + " DP", 789, 4, 211, 60, 23, Gold);
            string status = !qa && (!canSave || dirty) ? L("LỖI LƯU", "SAVE ERROR") : L("KẾT  ", "END  ") + Profile.Count(data.endings) + "/4";
            Btn(bar.transform, "gallery", status, 1012, 10, 179, 48, () => { gallery = true; Navigate(Page.Case); }, Plum);
            Btn(bar.transform, "close", L("Trở về   F8", "Back   F8"), 1214, 10, 230, 48, Close, Rose);
            DrawRoom();
            string[] names = { "Web", "666ch", L("Đăng bài", "Post"), "Live", L("Phòng", "Room"),
                L("Hồ sơ", "Cases"), "Overload" };
            for (int i = 0; i < names.Length; i++)
            {
                var tab = (Page)i;
                var tile = Btn(screen, "nav" + i, "", 524 + 140 * i, 100, 136, 52, () =>
                {
                    if (tab == Page.Web) GoWeb(-1);
                    if (tab == Page.Case) gallery = false;
                    if (tab == Page.Forum) thread = -1;
                    Navigate(tab);
                }, page == tab ? Accent : Surface);
                Label(tile, names[i], 2, 2, 132, 46, 21, page == tab ? Pink : White, TextAnchor.MiddleCenter);
                if (tab == Page.Post && data.Viral) Graphic(tile, "exclamation_icon", 107, -6, 28, 28);
            }
            panel = Window(screen, names[(int)page], 524, 159, 976, 687);
            Btn(panel, "windowBack", "", 895, -58, 77, 55, BackFromPage, "00000000");
            switch (page)
            {
                case Page.Web: Web(); break;
                case Page.Forum: Forum(); break;
                case Page.Post: Compose(); break;
                case Page.Live: Live(); break;
                case Page.Room: Shop(); break;
                case Page.Case: Cases(); break;
                case Page.Music: Music(); break;
            }
            FocusPage();
        }

        private void BackFromPage()
        {
            if (playing || broadcasting || ending >= 0) Back();
            else if (page != Page.Web) { GoWeb(-1); Navigate(Page.Web); }
            else if (history[cursor] != -1) { GoWeb(-1); Draw(); }
            else Close();
        }
    }
}
