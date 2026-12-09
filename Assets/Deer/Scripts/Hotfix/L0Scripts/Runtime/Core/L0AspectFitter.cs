using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(Camera))]
    public class L0AspectFitter : MonoBehaviour
    {
        private Camera _cam;
        private int _lastW, _lastH;

        private void Awake() => _cam = GetComponent<Camera>();

        private void Update()
        {
            if (Screen.width == _lastW && Screen.height == _lastH) return;
            _lastW = Screen.width;
            _lastH = Screen.height;
            Apply();
        }

        public void Apply()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            const float target = 4f / 3f;
            float window = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (window > target)
            {
                float w = target / window;
                _cam.rect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = window / target;
                _cam.rect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
        }
    }
}
