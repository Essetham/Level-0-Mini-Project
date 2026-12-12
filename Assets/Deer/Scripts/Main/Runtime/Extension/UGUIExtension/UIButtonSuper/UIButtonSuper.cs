// ================================================
//描 述 :  
//作 者 : 杜鑫 
//创建时间 : 2021-07-10 12-12-48  
//修改作者 : 杜鑫 
//修改时间 : 2021-07-10 12-12-48  
//版 本 : 0.1 
// ===============================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using System;
using TMPro;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.UI;
[CustomEditor(typeof(UIButtonSuper),true)]
[CanEditMultipleObjects]
public class UIButtonSuperEditor : ButtonEditor
{
    private SerializedProperty m_ButtonUISounds;
    private SerializedProperty m_CanClick;
    private SerializedProperty m_CanDoubleClick;
    private SerializedProperty m_DoubleClickIntervalTime;
    private SerializedProperty onDoubleClick;
    
    private SerializedProperty m_CanLongPress;
    private SerializedProperty m_ResponseOnceByPress;
    private SerializedProperty m_LongPressDurationTime;
    private SerializedProperty onPress;
    
    private SerializedProperty m_normalColor;
    private SerializedProperty m_disableColor;
    private SerializedProperty m_normalColorPreset;
    private SerializedProperty m_disableColorPreset;

    protected override void OnEnable()
    {
        base.OnEnable();
        
        m_ButtonUISounds = serializedObject.FindProperty("m_ButtonUISounds");
        m_CanClick = serializedObject.FindProperty("m_CanClick");
        m_CanDoubleClick = serializedObject.FindProperty("m_CanDoubleClick");
        m_DoubleClickIntervalTime = serializedObject.FindProperty("m_DoubleClickIntervalTime");
        onDoubleClick = serializedObject.FindProperty("onDoubleClick");
        
        m_CanLongPress = serializedObject.FindProperty("m_CanLongPress");
        m_ResponseOnceByPress = serializedObject.FindProperty("m_ResponseOnceByPress");
        m_LongPressDurationTime = serializedObject.FindProperty("m_LongPressDurationTime");
        onPress = serializedObject.FindProperty("onPress");
        
        m_normalColor = serializedObject.FindProperty("m_normalColor");
        m_disableColor = serializedObject.FindProperty("m_disableColor");
        m_normalColorPreset = serializedObject.FindProperty("m_normalColorPreset");
        m_disableColorPreset = serializedObject.FindProperty("m_disableColorPreset");
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        EditorGUILayout.PropertyField(m_ButtonUISounds);
        EditorGUILayout.PropertyField(m_CanClick);
        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(m_CanDoubleClick);
        EditorGUILayout.PropertyField(m_DoubleClickIntervalTime);
        EditorGUILayout.PropertyField(onDoubleClick);
        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(m_CanLongPress);
        EditorGUILayout.PropertyField(m_ResponseOnceByPress);
        EditorGUILayout.PropertyField(m_LongPressDurationTime);
        EditorGUILayout.PropertyField(onPress);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("文字颜色预设", EditorStyles.boldLabel);

        // Normal 颜色预设 Toggle 组
        EditorGUILayout.LabelField("可交互文字颜色");
        var normalPreset = (UIButtonSuper.NormalColorPreset)m_normalColorPreset.intValue;
        EditorGUILayout.BeginHorizontal();
        foreach (UIButtonSuper.NormalColorPreset preset in Enum.GetValues(typeof(UIButtonSuper.NormalColorPreset)))
        {
            var selected = normalPreset == preset;
            if (GUILayout.Toggle(selected, preset.ToString(), "Button") && !selected)
            {
                m_normalColorPreset.intValue = (int)preset;
                m_normalColor.colorValue = UIButtonSuper.GetNormalPresetColor(preset);
            }
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.PropertyField(m_normalColor);

        EditorGUILayout.Space();

        // Disable 颜色预设 Toggle 组
        EditorGUILayout.LabelField("不可交互文字颜色");
        var disablePreset = (UIButtonSuper.DisableColorPreset)m_disableColorPreset.intValue;
        EditorGUILayout.BeginHorizontal();
        foreach (UIButtonSuper.DisableColorPreset preset in Enum.GetValues(typeof(UIButtonSuper.DisableColorPreset)))
        {
            var selected = disablePreset == preset;
            if (GUILayout.Toggle(selected, preset.ToString(), "Button") && !selected)
            {
                m_disableColorPreset.intValue = (int)preset;
                m_disableColor.colorValue = UIButtonSuper.GetDisablePresetColor(preset);
            }
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.PropertyField(m_disableColor);

        serializedObject.ApplyModifiedProperties();
    }
}

#endif

public enum ButtonSoundType
{
    Down,
    Up,
    Click,
    Enter,
    Exit,
    Drag
}
public enum ButtonSoundAssetType
{
    Hotfix,
    Packed,
}
[Serializable]
public class ButtonSoundCell
{
    public ButtonSoundAssetType ButtonSoundAssetType = ButtonSoundAssetType.Hotfix;
    public ButtonSoundType ButtonSoundType = ButtonSoundType.Click;
    public string ButtonUISoundName = "ui_click_button";
    public string ButtonUISoundAssetGroup = "BaseAssets";
}

public delegate void ButtonBeginDragCallback(PointerEventData eventData);
public delegate void ButtonDragCallback(PointerEventData eventData);
public delegate void ButtonEndDragCallback(PointerEventData eventData);
public class UIButtonSuper : Button, IBeginDragHandler,IDragHandler,IEndDragHandler
{
    public List<ButtonSoundCell> m_ButtonUISounds = new List<ButtonSoundCell>() {new ButtonSoundCell()};
    [Tooltip("是否可以点击")]
    public bool m_CanClick = true;
    [Tooltip("是否可以双击")]
    public bool m_CanDoubleClick = false;
    [Tooltip("双击间隔时长")]
    public float m_DoubleClickIntervalTime = 0.1f;
    [Tooltip("双击事件")]
    public ButtonClickedEvent onDoubleClick;
    [Tooltip("是否可以长按")]
    public bool m_CanLongPress = false;
    [Tooltip("长按是否只响应一次")]
    public bool m_ResponseOnceByPress = false;
    [Tooltip("长按满足间隔")]
    public float m_LongPressDurationTime = 1;
    [Tooltip("长按事件")]
    public ButtonClickedEvent onPress;
    public ButtonBeginDragCallback onBeginDrag;
    public ButtonDragCallback onDrag;
    public ButtonEndDragCallback onEndDrag;

    public enum NormalColorPreset
    {
        White,
        Blue,
        Yellow,
        Red,
    }

    public enum DisableColorPreset
    {
        White,
        Gray,
    }

    public static Color GetNormalPresetColor(NormalColorPreset preset)
    {
        return preset switch
        {
            NormalColorPreset.Yellow   => ColorUtility.TryParseHtmlString("#B35F0F", out var c1) ? c1 : Color.white,
            NormalColorPreset.Blue => ColorUtility.TryParseHtmlString("#0E6D94", out var c2) ? c2 : Color.white,
            NormalColorPreset.Red    => ColorUtility.TryParseHtmlString("#871400", out var c3) ? c3 : Color.white,
            _                        => Color.white,
        };
    }

    public static Color GetDisablePresetColor(DisableColorPreset preset)
    {
        return preset switch
        {
            DisableColorPreset.Gray => ColorUtility.TryParseHtmlString("#6B6E80", out var c) ? c : Color.white,
            _                       => Color.white,
        };
    }

    public NormalColorPreset m_normalColorPreset = NormalColorPreset.White;
    public DisableColorPreset m_disableColorPreset = DisableColorPreset.White;

    [Tooltip("可交互时文字颜色")] public Color m_normalColor = Color.white;
    [Tooltip("不可交互时文字颜色")] public Color m_disableColor = Color.white;

    #region PC
    public ButtonClickedEvent onClickLeft;
    public ButtonClickedEvent onClickRight;
    public ButtonClickedEvent onDoubleClickLeft;
    public ButtonClickedEvent onDoubleClickRight;
    public ButtonClickedEvent onPressLeft;
    public ButtonClickedEvent onPressRight;
    private PointerEventData pointerDownEventData;
    #endregion

 
    private bool isDown = false;
    private bool isPress = false;
    private bool isDownExit = false;
    private float downTime = 0;

    private int fingerId = int.MinValue;
    public bool IsDraging { get { return fingerId != int.MinValue; } } //摇杆拖拽状态
    public int FingerId { get { return fingerId; } }

    private float clickIntervalTime = 0;
    private int clickTimes = 0;

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);

        var txt = transform.GetComponentInChildren<TMP_Text>();
        if (txt is null)
        {
            return;
        }

        switch (state)
        {
            case SelectionState.Normal:
                txt.color = m_normalColor;
                break;
            case SelectionState.Disabled:
                txt.color = m_disableColor;
                break;
        }
    }
    


    void Update() {
        if (!interactable)
        {
            return;
        }
        if (isDown) {
            if (!m_CanLongPress)
            {
                return;
            }
            if (m_ResponseOnceByPress && isPress) {
                return;
            }
            downTime += Time.deltaTime;
            if (downTime > m_LongPressDurationTime) {
                isPress = true;
                onPress?.Invoke();
                OnDoAction(onPressLeft,onPressRight);
            }
        }
        if (clickTimes >= 1) {
            if (!m_CanLongPress && !m_CanDoubleClick && m_CanClick)
            {
                clickTimes = 0;
                onClick?.Invoke();
                OnDoAction(onClickLeft,onClickRight);
            }
            else 
            {
                clickIntervalTime += Time.deltaTime;
                if (clickIntervalTime >= m_DoubleClickIntervalTime)
                {
                    if (clickTimes >= 2)
                    {
                        clickTimes = 0;
                        if (m_CanDoubleClick)
                        {
                            onDoubleClick?.Invoke();
                            OnDoAction(onDoubleClickLeft,onDoubleClickRight);
                        }
                    }
                    else
                    {
                        clickTimes = 0;
                        if (m_CanClick)
                        {
                            onClick?.Invoke();
                            OnDoAction(onClickLeft,onClickRight);
                        }
                    }
                    clickIntervalTime = 0;
                }
            }

        }
    }

    void OnDoAction(ButtonClickedEvent leftAction, ButtonClickedEvent rightAction)
    {
        if (pointerDownEventData != null)
        {
            if (pointerDownEventData.button == PointerEventData.InputButton.Right)
            {
                rightAction?.Invoke();
            }else if (pointerDownEventData.button == PointerEventData.InputButton.Left)
            {
                leftAction?.Invoke();
            }
        }
    }

    /// <summary>
    /// 是否按钮按下
    /// </summary>
    public bool IsDown 
    {
        get { return isDown; }
    }
    /// <summary>
    /// 是否按钮长按
    /// </summary>
    public bool IsPress 
    { 
        get { return isPress; }
    }
    /// <summary>
    /// 是否按钮按下后离开按钮位置
    /// </summary>
    public bool IsDownExit
    {
        get { return isDownExit; }
    }

    public ButtonSoundCell GetButtonSound(ButtonSoundType buttonSoundType)
    {
        foreach (var buttonSound in m_ButtonUISounds)
        {
            if (buttonSound.ButtonSoundType == buttonSoundType)
            {
                return buttonSound;
            }
        }
        return null;
    }

    private void PlayButtonSound(ButtonSoundType buttonSoundType)
    {
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (!interactable)
        {
            return;
        }
        PlayButtonSound(ButtonSoundType.Enter);
    }

    public override void OnPointerDown(PointerEventData eventData) {
        base.OnPointerDown(eventData);
        if (!interactable)
        {
            return;
        }
        if (eventData.pointerId < -1 || IsDraging) return; //适配 Touch：只响应一个Touch；适配鼠标：只响应左键
        fingerId = eventData.pointerId;
        isDown = true;
        isDownExit = false;
        downTime = 0;
        pointerDownEventData = eventData;
        PlayButtonSound(ButtonSoundType.Down);
    }
    public override void OnPointerUp(PointerEventData eventData) {
        base.OnPointerUp(eventData);
        if (!interactable)
        {
            return;
        }
        if (fingerId != eventData.pointerId) return;//正确的手指抬起时才会；
        fingerId = int.MinValue;
        isDown = false;
        isDownExit = true;
        pointerDownEventData = null;
        PlayButtonSound(ButtonSoundType.Up);
    }
    public override void OnPointerExit(PointerEventData eventData) {
        base.OnPointerExit(eventData);
        if (!interactable)
        {
            return;
        }
        if (fingerId != eventData.pointerId) return;//正确的手指抬起时才会；
        isPress = false;
        isDownExit = true ;
        PlayButtonSound(ButtonSoundType.Exit);
    }
    public override void OnPointerClick(PointerEventData eventData) {
        if (!interactable)
        {
            return;
        }
        pointerDownEventData = eventData;
        if (!isPress ) {
            clickTimes += 1;
        }
        else
            isPress = false;
        PlayButtonSound(ButtonSoundType.Click);
    }
    public void OnBeginDrag(PointerEventData eventData)
    {
        onBeginDrag?.Invoke(eventData);
    }
    public void OnDrag(PointerEventData eventData)
    {
        PlayButtonSound(ButtonSoundType.Drag);
        onDrag?.Invoke(eventData);
    }
    public void OnEndDrag(PointerEventData eventData)
    {
        onEndDrag?.Invoke(eventData);
    }
    public override void OnSubmit(BaseEventData eventData)
    {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_EDITOR
        base.OnSubmit(eventData);
#endif
    }
}