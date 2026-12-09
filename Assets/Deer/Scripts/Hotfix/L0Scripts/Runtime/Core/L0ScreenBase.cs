using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public abstract class L0ScreenBase : MonoBehaviour
    {
        public CanvasGroup Group;
        public abstract L0Screen Id { get; }
        public virtual void Build(L0DemoContext ctx) { }
        public virtual void OnShow() { }
        public virtual void OnHide() { }
    }
}
