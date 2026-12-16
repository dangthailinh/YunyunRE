using System;
using System.Collections.Generic;
using System.Linq;
using App;
using App.Audio;
using App.UI;
using ILib.ServInject;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        private AppGameState menuOwner;

        private static GameObject Prefab(string resource)
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (!prefab) throw new InvalidOperationException("Missing game prefab: " + resource);
            return prefab;
        }

        private void LoadGraphics()
        {
            if (art.Count != 0) return;
            string[] sources = {
                "UI/UISNSList", "UI/UISNSListItem", "UI/UIDialog", "UI/UIHelp", "UI/UIScoreList",
                "UI/UIScoreItem", "UI/UIInGame", "UI/UIInGameResult", "UI/UIMAMATalkList", "InGame/DefaultNote"
            };
            foreach (var path in sources)
            {
                foreach (var image in Prefab(path).GetComponentsInChildren<Image>(true))
                {
                    if (image.sprite) art[image.sprite.name] = image.sprite;
                }
            }
        }

        private Image Graphic(Transform parent, string key, float x, float y, float w, float h, bool fit = false)
        {
            var image = Box(parent, x, y, w, h, White);
            image.sprite = art[key];
            image.preserveAspect = fit;
            image.useSpriteMesh = true;
            return image;
        }

        private void UpdateMenu()
        {
            var scene = Current();
            if (!IsDesktop(scene))
            {
                if (launcher) launcher.gameObject.SetActive(false);
                return;
            }
            if (menuOwner != scene || !launcher)
            {
                if (launcher) Destroy(launcher.gameObject);
                menuOwner = scene;
                if (scene is HUDScene)
                {
                    var hud = ServInjector.Resolve<IHUD>() as HUD;
                    if (!hud) return;
                    LoadGraphics();
                    var button = Btn(hud.transform, "open", "DENPA   F8", 0, 0, 208, 54, Open, Plum, 23);
                    button.anchorMin = button.anchorMax = button.pivot = Vector2.one;
                    button.anchoredPosition = new Vector2(-42, -92);
                    launcher = button;
                }
                else
                {
                    var stack = scene.GameUI.UIStack;
                    var title = stack.GetComponentsInChildren<AppUIControl>(true)
                        .FirstOrDefault(t => t.name.StartsWith("UITitle("));
                    if (!title) return;
                    var contents = title.transform.Find("Contents");
                    if (!contents) return;
                    launcher = contents.Find("open") as RectTransform;
                    if (!launcher) launcher = InstallTitleItem(contents);
                }
            }
            launcher.gameObject.SetActive(true);
        }

        private RectTransform InstallTitleItem(Transform contents)
        {
            // Use the title artwork without copying Exit's bound actions.
            var exit = (RectTransform)contents.Find("Exit");
            var prototype = exit.GetComponent<Button>();
            var item = Node(contents, "open", 0, 0, exit.sizeDelta.x, exit.sizeDelta.y);
            item.anchorMin = exit.anchorMin;
            item.anchorMax = exit.anchorMax;
            item.pivot = exit.pivot;
            var image = item.gameObject.AddComponent<Image>();
            image.sprite = exit.GetComponent<Image>().sprite;
            var button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = prototype.colors;
            button.transition = prototype.transition;
            button.spriteState = prototype.spriteState;
            button.onClick.AddListener(Open);
            item.gameObject.AddComponent<ButtonSE>();
            var label = Instantiate(exit.GetComponentInChildren<Text>(true), item, false);
            foreach (var behaviour in label.GetComponents<Behaviour>())
            {
                if (behaviour.GetType().Name == "LocalizeStringEvent") behaviour.enabled = false;
            }
            label.text = "DENPA.EXE";
            label.raycastTarget = false;
            item.SetSiblingIndex(exit.GetSiblingIndex());
            string[] ids = { "Exit", "open", "Extra", "Load", "Start" };
            for (int i = 1; i < ids.Length; i++)
            {
                var target = (RectTransform)contents.Find(ids[i]);
                target.anchoredPosition = exit.anchoredPosition + new Vector2(0, 103 * i);
            }
            return item;
        }

        private void FocusPage()
        {
            if (!EventSystem.current || !screen || UnityEngine.InputSystem.Gamepad.current == null) return;
            var first = panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.interactable && b.name != "windowBack");
            if (first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void DrawBackground()
        {
            var background = Prefab("UI/UIYunYunMode").transform.Find("Contents/Root/BG_QCHAN");
            var room = (RectTransform)Instantiate(background, stage, false);
            room.anchorMin = room.anchorMax = room.pivot = new Vector2(.5f,.5f);
            room.anchoredPosition = Vector2.zero;
            room.localScale = Vector3.one;
            room.sizeDelta = new Vector2(1584, 865);
            foreach (var image in room.GetComponentsInChildren<Image>(true)) image.raycastTarget = false;
            Box(stage, 0, 0, 1536, 864, "05032095").raycastTarget = true;
        }
    }
}
