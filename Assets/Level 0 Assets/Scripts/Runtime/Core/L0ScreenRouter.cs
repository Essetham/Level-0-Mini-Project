using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0ScreenRouter : MonoBehaviour
    {
        public readonly List<L0ScreenBase> Screens = new List<L0ScreenBase>();
        public L0Screen Current { get; private set; } = L0Screen.Library;
        private bool _busy;
        private int _navigationVersion;
        public bool ReturningFromPouch { get; private set; }

        public void Add(L0ScreenBase screen)
        {
            Screens.Add(screen);
            if (screen.Group != null)
            {
                screen.Group.alpha = 0;
                screen.Group.blocksRaycasts = false;
                screen.Group.interactable = false;
            }
        }

        public void Show(L0Screen id, bool instant = false)
        {
            L0DemoContext.Current?.Audio?.StopVoice();
            int version = ++_navigationVersion;
            if (id == L0Screen.Pouch)
            {
                var star = Screens.Find(s => s.Id == L0Screen.StarLibrary);
                if (star == null) return;
                if (Current != L0Screen.StarLibrary || !star.gameObject.activeSelf)
                    ShowImmediate(L0Screen.StarLibrary, true);
                StartCoroutine(OpenPouch(version, instant));
                return;
            }
            ShowImmediate(id, instant);
        }

        private IEnumerator OpenPouch(int version, bool instant)
        {
            yield return new WaitForSecondsRealtime(0.75f);
            yield return new WaitForEndOfFrame();
            if (version != _navigationVersion || Current != L0Screen.StarLibrary) yield break;
            var pouch = Screens.Find(s => s.Id == L0Screen.Pouch) as L0PouchScreen;
            if (pouch != null && pouch.CaptureBackdrop(Camera.main))
                ShowImmediate(L0Screen.Pouch, instant);
        }

        private void ShowImmediate(L0Screen id, bool instant)
        {
            ReturningFromPouch = Current == L0Screen.Pouch && id == L0Screen.StarLibrary;
            Current = id;
            if (L0DemoContext.Current != null) L0DemoContext.Current.State.screen = (int)id;
            foreach (var s in Screens)
            {
                bool active = s.Id == id;
                if (active)
                {
                    s.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    var rt = (RectTransform)s.transform;
                    rt.DOKill();
                    if (instant)
                    {
                        rt.anchoredPosition = Vector2.zero;
                        rt.localScale = Vector3.one;
                    }
                    else if (id == L0Screen.StarLibrary || id == L0Screen.Pouch || id == L0Screen.Album)
                    {
                        rt.anchoredPosition = Vector2.zero;
                        rt.localScale = Vector3.one * 0.97f;
                        rt.DOScale(1f, 0.3f).SetEase(Ease.OutCubic);
                    }
                    else
                    {
                        rt.localScale = Vector3.one;
                        rt.anchoredPosition = new Vector2(40f, 0f);
                        rt.DOAnchorPos(Vector2.zero, 0.3f).SetEase(Ease.OutCubic);
                    }
                    s.OnShow();
                    if (s.Group != null)
                    {
                        s.Group.blocksRaycasts = true;
                        s.Group.interactable = true;
                        if (instant) s.Group.alpha = 1;
                        else
                        {
                            s.Group.alpha = 0;
                            s.Group.DOFade(1f, 0.28f).SetEase(Ease.OutQuad);
                        }
                    }
                }
                else
                {
                    var rt = (RectTransform)s.transform;
                    rt.DOKill();
                    rt.anchoredPosition = Vector2.zero;
                    rt.localScale = Vector3.one;
                    if (s.Group != null)
                    {
                        s.Group.blocksRaycasts = false;
                        s.Group.interactable = false;
                        s.Group.DOKill();
                        s.Group.alpha = 0;
                    }
                    s.OnHide();
                    s.gameObject.SetActive(false);
                }
            }
            ReturningFromPouch = false;
        }

        public void RefreshCurrent()
        {
            foreach (var s in Screens)
                if (s.Id == Current) s.OnShow();
        }
    }
}
