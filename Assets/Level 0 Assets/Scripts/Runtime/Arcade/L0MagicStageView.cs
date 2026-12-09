using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public sealed class L0MagicStageView : MonoBehaviour
    {
        [Serializable]
        private sealed class LayerLayout
        {
            public LayerRect[] layers;
            public LayerPivot[] pivots;
        }

        [Serializable]
        private sealed class LayerPivot
        {
            public string name;
            public float x;
            public float y;
        }

        [Serializable]
        private sealed class LayerRect
        {
            public string name;
            public float x;
            public float y;
            public float width;
            public float height;
        }

        private sealed class Patron
        {
            public int id;
            public int index;
            public int group;
            public float x;
            public float y;
            public int facing;
            public RectTransform root;
            public CanvasGroup opacity;
            public Fade opacityFade;
            public RectTransform exit;
            public RectTransform stride;
            public RectTransform body;
            public RectTransform leftPaw;
            public RectTransform rightPaw;
            public Vector2 leftPawInitial;
            public Vector2 rightPawInitial;
            public Image feet;
            public Image scuff;
            public Vector2 scuffInitial;
            public Image idleEyes;
            public Image pleasedEyes;
            public Image booEyes;
            public Image smile;
            public Image pleasedMouth;
            public Image booMouth;
            public Image applause;
            public Image dismay;
        }

        private struct Fade
        {
            private float _from;
            private float _to;
            private float _at;
            private float _duration;

            public void Reset(float value)
            {
                _from = _to = value;
                _duration = 0f;
            }

            public void Set(float now, float target, float duration)
            {
                float current = Value(now);
                if (Mathf.Approximately(_to, target) && _duration > 0f) return;
                _from = current;
                _to = target;
                _at = now;
                _duration = duration;
            }

            public float Value(float now)
            {
                if (_duration <= 0f) return _to;
                float t = Mathf.Clamp01((now - _at) / _duration);
                return Mathf.LerpUnclamped(_from, _to, Bezier(t, .25f, .1f, .25f, 1f));
            }
        }

        private static readonly Vector2[] PatronPositions =
        {
            new Vector2(65, 462), new Vector2(140, 475), new Vector2(225, 458), new Vector2(312, 479),
            new Vector2(411, 465), new Vector2(504, 478), new Vector2(596, 461), new Vector2(693, 478),
            new Vector2(791, 466), new Vector2(886, 476), new Vector2(980, 461), new Vector2(1053, 476)
        };
        private static readonly int[][] Groups = { new[] { 7, 6, 5, 4 }, new[] { 0, 1, 2, 3 }, new[] { 11, 10, 9, 8 } };
        private readonly Dictionary<string, LayerRect> _layout = new Dictionary<string, LayerRect>();
        private readonly Dictionary<string, LayerPivot> _pivots = new Dictionary<string, LayerPivot>();
        private readonly List<Patron> _patrons = new List<Patron>();
        private readonly Image[] _background = new Image[4];
        private readonly Image[] _floor = new Image[4];
        private readonly Image[] _curtains = new Image[4];
        private readonly Image[] _spots = new Image[2];
        private readonly Image[] _sideBeams = new Image[2];
        private readonly Image[] _accompanists = new Image[2];
        private readonly Image[] _lampHalos = new Image[11];
        private Image _lamps;
        private readonly float[] _audienceExit = { -1f, -1f, -1f };
        private L0DemoContext _ctx;
        private RectTransform _stage;
        private RectTransform _performer;
        private RectTransform _ready;
        private RectTransform _breath;
        private RectTransform _beat;
        private RectTransform _motion;
        private RectTransform _facingRoot;
        private RectTransform _cape;
        private RectTransform _frontLeg;
        private RectTransform _backLeg;
        private RectTransform _frontArm;
        private RectTransform _backArm;
        private RectTransform _torso;
        private RectTransform _head;
        private RectTransform _hat;
        private RectTransform _wand;
        private RectTransform _chair;
        private RectTransform _chairSeat;
        private Image _chairTouch;
        private RectTransform _lid;
        private RectTransform _rabbit;
        private RectTransform _shadow;
        private Image _seatedLegs;
        private Image _blindfold;
        private Image _card;
        private Image _drum;
        private Image _flourishStar;
        private Image _boxGlow;
        private Image _boxMagic;
        private Image _centerLight;
        private L0MagicLightGraphic _focusShade;
        private L0MagicLightGraphic _focusBeam;
        private L0MagicLightGraphic _demoBeam;
        private Image _demoShade;
        private Fade _focusShadeFade;
        private Fade _focusBeamFade;
        private Fade _demoShadeFade;
        private Fade _demoBeamFade;
        private Fade _spotFade;
        private Fade _centerFade;
        private Fade _sideFade;
        private Fade _performerFade;
        private Fade _boxFade;
        private Fade _boxLightFade;
        private RectTransform _phraseRoot;
        private RectTransform _phraseMarker;
        private Image _phraseLeft;
        private Image _phraseRight;
        private Image _phraseStars;
        private CanvasGroup _phraseAlpha;
        private RectTransform _cueRoot;
        private Image _cueCurtain;
        private Image _cuePool;
        private Image _cueAura;
        private Image _cueCharge;
        private Image _cueBolt;
        private Image[] _cueSparks;
        private CanvasGroup _cueAlpha;
        private Fade _cueGroupFade;
        private Fade _cueCurtainFade;
        private Fade _cuePoolFade;
        private Image _curtainLight;
        private RectTransform _curtainRoot;
        private RectTransform _curtainMagicianEnter;
        private RectTransform _curtainMagicianBow;
        private RectTransform _curtainRabbitEnter;
        private RectTransform _curtainRabbitBow;
        private CanvasGroup _curtainMagicianAlpha;
        private CanvasGroup _curtainRabbitAlpha;
        private Image _curtainMagicianEyes;
        private Image _curtainMagicianBowEyes;
        private Image _curtainRabbitEyes;
        private CanvasGroup _performerAlpha;
        private CanvasGroup _boxAlpha;
        private Vector2 _rabbitInitial;
        private Vector2 _motionInitial;
        private Vector2 _beatInitial;
        private Vector2 _readyInitial;
        private Vector2 _breathInitial;
        private Vector2 _hatInitial;
        private Vector2 _chairSeatInitial;
        private Vector2[] _seatedPartInitial;
        private Vector2 _capeInitial;
        private Vector2 _boxMagicInitial;
        private Vector2 _blindfoldInitial;
        private Vector2 _phraseMarkerInitial;
        private Vector2 _cueAuraInitial;
        private Vector2 _cueChargeInitial;
        private Vector2[] _cueSparkInitial;
        private string _action = "idle";
        private string _reaction = "idle";
        private float _reactionEnd;
        private float _reactionAt;
        private float _time;
        private float _motionTime;
        private float _actionAt;
        private float _actAt;
        private float _x = 520f;
        private float _velocity;
        private float _lift;
        private float _facing = 1f;
        private int _act;
        private int _audience = 3;
        private bool _seated;
        private bool _running;
        private bool _paused;
        private bool _demo;
        private bool _demoActive;
        private bool _demoProp;
        private bool _boxOpen;
        private bool _boxContactPending;
        private bool _boxPhrase;
        private bool _boxPerformance;
        private bool _solo;
        private bool _blindfoldEnabled;
        private bool _performance;
        private float _lidAngle;
        private float _rabbitOffset = 148f;
        private float _boxStarted;
        private float _lidFrom;
        private float _rabbitFrom;
        private float _blindfoldAt = -1f;
        private float _blindfoldAlpha;
        private float _blindfoldY = -5f;
        private float _blindfoldAlphaFrom;
        private float _blindfoldYFrom = -5f;
        private float _brakeUntil;
        private bool _move;
        private bool _moveSeated;
        private bool _moveSteps;
        private float _moveFrom;
        private float _moveTo;
        private float _moveStart;
        private float _moveDuration;
        private float _hopStart;
        private float _landingAt = -1f;
        private float _curtainAt = -1f;
        private float _curtainLength;
        private float _curtainFrom;
        private int _flourish;
        private int _flourishPhase = -1;
        private float _flourishAt;
        private Action _flourishImpact;
        private float _starAt = -1f;
        private float _throwAt = -1f;
        private float _throwFacing;
        private Action _throwRelease;
        private bool _throwReleased;
        private float _phraseAt = -1f;
        private float _phraseLength;
        private float _phraseX;
        private float _beatAt = -1f;
        private bool _beatDownbeat;
        private long _beatNumber;
        private readonly float[] _lampAt = new float[11];
        private readonly float[] _lampStart = new float[11];
        private readonly float[] _lampDuration = new float[11];

        public float ActorX => _x;
        public float Velocity => _velocity;
        public string ActorAction => _action;
        public bool Seated => _seated;
        public bool BoxOpen => _boxOpen;
        public int Audience => _audience;
        public int Act => _act;
        public event Action<string> Contact;

        public void Initialize(L0DemoContext ctx, RectTransform clip)
        {
            _ctx = ctx;
            if (ctx == null || ctx.Config == null || ctx.Config.magicLayerGeometry == null)
                throw new InvalidOperationException("Magic native layer geometry is not bound.");
            var data = JsonUtility.FromJson<LayerLayout>(ctx.Config.magicLayerGeometry.text);
            if (data == null || data.layers == null || data.pivots == null)
                throw new InvalidOperationException("Magic native layer geometry is invalid.");
            foreach (var item in data.layers) _layout.Add(item.name, item);
            foreach (var item in data.pivots) _pivots.Add(item.name, item);
            _stage = L0UI.Local(clip, "StageCoordinates", 0, 0, 1100, 510);
            _stage.localScale = new Vector3(clip.rect.width / (1100f * L0UI.Scale),
                clip.rect.height / (510f * L0UI.Scale), 1f);
            BuildStage();
            SetAct(0);
            ResetScene(false);
        }

        private void BuildStage()
        {
            for (int i = 0; i < 4; i++) _background[i] = Layer(_stage, "Background" + i, "stage/background_" + i);
            _centerLight = Layer(_stage, "CenterLight", "stage/center_light");
            _centerLight.color = new Color(1f, 1f, 1f, .76f);
            for (int i = 0; i < 4; i++) _floor[i] = Layer(_stage, "Floor" + i, "stage/floor_" + i);
            for (int i = 0; i < 2; i++) _spots[i] = Layer(_stage, "Spot" + i, "stage/spot_" + i);
            for (int i = 0; i < 2; i++) _sideBeams[i] = Layer(_stage, "SideBeam" + i, "stage/side_beam_" + i);
            for (int i = 0; i < 4; i++) _curtains[i] = Layer(_stage, "Curtains" + i, "stage/curtains_" + i);
            _chair = Layer(_stage, "Chair", "stage/chair").rectTransform;
            _chairSeat = Layer(_stage, "ChairSeat", "stage/chair_seat").rectTransform;
            _chairSeatInitial = _chairSeat.anchoredPosition;
            _chairTouch = Layer(_stage, "ChairTouch", "stage/chair_touch");
            var touchBounds = _layout["magic/stage/chair_touch"];
            SetLayerPivot(_chairTouch.rectTransform, touchBounds, touchBounds.x + touchBounds.width * .5f,
                touchBounds.y + touchBounds.height * .5f);
            _chairTouch.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) _accompanists[i] = Layer(_stage, "Accompanist" + i, "stage/accompanist_" + i);
            var shadeClip = L0UI.Local(_stage, "ShadeClip", 0, 0, 1100, 445);
            shadeClip.gameObject.GetOrAdd<RectMask2D>();
            _focusShade = Light(shadeClip, "FocusShade", L0MagicLightGraphic.Kind.FocusShade);
            _demoShade = L0UI.LImg(shadeClip, "DemoShade", 0, 0, 1100, 445, L0Colors.Hex("#251734"));
            _demoBeam = Light(shadeClip, "DemoBeam", L0MagicLightGraphic.Kind.DemoBeam);
            var box = L0UI.Local(_stage, "BoxLayers", 0, 0, 1100, 510);
            _boxAlpha = box.gameObject.GetOrAdd<CanvasGroup>();
            Layer(box, "BoxShadow", "stage/box_shadow");
            _boxGlow = Layer(box, "BoxGlow", "stage/box_glow");
            Layer(box, "BoxBack", "stage/box_back");
            _boxMagic = Layer(box, "BoxMagic", "stage/box_magic");
            var magicBounds = _layout["magic/stage/box_magic"];
            SetLayerPivot(_boxMagic.rectTransform, magicBounds, magicBounds.x + magicBounds.width * .5f,
                magicBounds.y + magicBounds.height * .5f);
            _boxMagicInitial = _boxMagic.rectTransform.anchoredPosition;
            var window = Layer(box, "RabbitWindow", "stage/box_rabbit_mask");
            var mask = window.gameObject.GetOrAdd<Mask>();
            mask.showMaskGraphic = false;
            var rabbit = Layer(window.rectTransform, "Rabbit", "stage/box_rabbit", _layout["magic/stage/box_rabbit_mask"]);
            _rabbit = rabbit.rectTransform;
            _rabbitInitial = _rabbit.anchoredPosition;
            Layer(box, "BoxFront", "stage/box_front");
            _lid = Layer(box, "BoxLid", "stage/box_lid").rectTransform;
            SetLayerPivot(_lid, _layout["magic/stage/box_lid"], 704.34f, 343.02f);
            var beamClip = L0UI.Local(_stage, "BeamClip", 0, 0, 1100, 445);
            beamClip.gameObject.GetOrAdd<RectMask2D>();
            _focusBeam = Light(beamClip, "FocusBeam", L0MagicLightGraphic.Kind.FocusBeam);
            BuildEffects();
            _shadow = Layer(_stage, "ActorShadow", "stage/shadow").rectTransform;
            SetLayerPivot(_shadow, _layout["magic/stage/shadow"], 520f, 390f);
            BuildPerformer();
            BuildCurtain();
            Layer(_stage, "FloorRail", "stage/floor_rail");
            _lamps = Layer(_stage, "Lamps", "stage/lamps");
            for (int i = 0; i < 11; i++) _lampHalos[i] = Layer(_stage, "LampHalo" + i, "stage/lamp_halo_" + i);
            Layer(_stage, "SeatsBack", "stage/seats_back");
            BuildAudience();
            Layer(_stage, "FloorEdge", "stage/floor_edge");
            Layer(_stage, "Paper", "stage/paper");
            UpdateBox();
            UpdateActorPosition();
            SetLightTargets(0f);
            UpdateLighting();
        }

        private static L0MagicLightGraphic Light(Transform parent, string name, L0MagicLightGraphic.Kind kind)
        {
            var rect = L0UI.Local(parent, name, 0, 0, 1100, 445);
            rect.gameObject.GetOrAdd<CanvasRenderer>();
            var graphic = rect.gameObject.GetOrAdd<L0MagicLightGraphic>();
            graphic.raycastTarget = false;
            graphic.Set(kind, 520f);
            return graphic;
        }

        private void BuildEffects()
        {
            _phraseRoot = L0UI.Local(_stage, "PhraseLights", 0, 0, 1100, 510);
            _phraseAlpha = _phraseRoot.gameObject.GetOrAdd<CanvasGroup>();
            _phraseLeft = Layer(_phraseRoot, "LeftRay", "stage/phrase_ray_left");
            _phraseRight = Layer(_phraseRoot, "RightRay", "stage/phrase_ray_right");
            var leftBounds = _layout["magic/stage/phrase_ray_left"];
            var rightBounds = _layout["magic/stage/phrase_ray_right"];
            SetLayerPivot(_phraseLeft.rectTransform, leftBounds, leftBounds.x, leftBounds.y + leftBounds.height * .1f);
            SetLayerPivot(_phraseRight.rectTransform, rightBounds, rightBounds.x + rightBounds.width, rightBounds.y + rightBounds.height * .1f);
            _phraseMarker = L0UI.Local(_phraseRoot, "Marker", 0, 0, 1100, 510);
            _phraseMarkerInitial = _phraseMarker.anchoredPosition;
            Layer(_phraseMarker, "Pool", "stage/phrase_pool");
            _phraseStars = Layer(_phraseMarker, "Stars", "stage/phrase_stars");
            var starsBounds = _layout["magic/stage/phrase_stars"];
            SetLayerPivot(_phraseStars.rectTransform, starsBounds,
                starsBounds.x + starsBounds.width * .5f, starsBounds.y + starsBounds.height * .85f);
            _phraseRoot.gameObject.SetActive(false);
            _cueRoot = L0UI.Local(_stage, "VanishEffects", 0, 0, 1100, 510);
            _cueAlpha = _cueRoot.gameObject.GetOrAdd<CanvasGroup>();
            _cueCurtain = Layer(_cueRoot, "Curtain", "stage/vanish_curtain");
            _cuePool = Layer(_cueRoot, "Pool", "stage/vanish_pool");
            _cueAura = Layer(_cueRoot, "Aura", "stage/vanish_aura");
            SetLayerPivot(_cueAura.rectTransform, _layout["magic/stage/vanish_aura"], 547f, 219f);
            _cueAuraInitial = _cueAura.rectTransform.anchoredPosition;
            _cueSparks = new Image[13];
            _cueSparkInitial = new Vector2[13];
            for (int i = 0; i < _cueSparks.Length; i++)
            {
                _cueSparks[i] = Layer(_cueRoot, "Spark" + i, "stage/vanish_spark_" + i);
                SetLayerPivot(_cueSparks[i].rectTransform, _layout["magic/stage/vanish_spark_" + i], 547f, 208f);
                _cueSparkInitial[i] = _cueSparks[i].rectTransform.anchoredPosition;
            }
            _cueCharge = Layer(_cueRoot, "Charge", "stage/vanish_charge");
            var charge = _layout["magic/stage/vanish_charge"];
            SetLayerPivot(_cueCharge.rectTransform, charge, charge.x + charge.width * .5f, charge.y + charge.height * .5f);
            _cueChargeInitial = _cueCharge.rectTransform.anchoredPosition;
            _cueBolt = Layer(_cueRoot, "Bolt", "stage/vanish_bolt");
            _cueRoot.gameObject.SetActive(false);
        }

        private void BuildPerformer()
        {
            _performer = ActorContainer(_stage, "Performer");
            _performerAlpha = _performer.gameObject.GetOrAdd<CanvasGroup>();
            _ready = ActorContainer(_performer, "Ready");
            _readyInitial = _ready.anchoredPosition;
            _breath = ActorContainer(_ready, "Breath");
            _breathInitial = _breath.anchoredPosition;
            _beat = ActorContainer(_breath, "Beat");
            _beatInitial = _beat.anchoredPosition;
            _motion = ActorContainer(_beat, "Motion");
            _motionInitial = _motion.anchoredPosition;
            _facingRoot = ActorContainer(_motion, "Facing");
            _cape = ActorPart(_facingRoot, "Cape", "cape", -4.15f, -101.54f).rectTransform;
            _capeInitial = _cape.anchoredPosition;
            _backLeg = ActorPart(_facingRoot, "BackLeg", "back_leg", -19.5286f, -51.58f).rectTransform;
            _frontLeg = ActorPart(_facingRoot, "FrontLeg", "front_leg", 20.4625f, -50.64f).rectTransform;
            _seatedLegs = ActorPart(_facingRoot, "SeatedLegs", "seated_legs", 0, 0);
            _backArm = ActorPart(_facingRoot, "BackArm", "back_arm", -17.5f, -93.15f).rectTransform;
            ActorPart(_backArm, "BackHand", "back_hand", 0, 0);
            _torso = ActorPart(_facingRoot, "Torso", "torso", 0, 0).rectTransform;
            _head = ActorPart(_facingRoot, "Head", "head", -4.2765f, -117.888f).rectTransform;
            _hat = ActorPart(_head, "Hat", "hat", 0, 0).rectTransform;
            _hatInitial = _hat.anchoredPosition;
            ActorPart(_head, "Face", "head_face", 0, 0);
            _blindfold = ActorPart(_head, "Blindfold", "blindfold", 0, 0);
            _blindfoldInitial = _blindfold.rectTransform.anchoredPosition;
            ActorPart(_head, "Mouth", "head_mouth", 0, 0);
            _frontArm = ActorPart(_facingRoot, "FrontArm", "front_arm", 18f, -92f).rectTransform;
            _seatedPartInitial = new[] { _torso.anchoredPosition, _head.anchoredPosition,
                _backArm.anchoredPosition, _frontArm.anchoredPosition };
            _wand = ActorPart(_frontArm, "Wand", "wand", 54f, -83f).rectTransform;
            _card = ActorPart(_frontArm, "Card", "card", 0, 0);
            ActorPart(_frontArm, "FrontHand", "front_hand", 0, 0);
            _drum = ActorPart(_facingRoot, "Drum", "drum", 0, 0);
            _flourishStar = ActorPart(_facingRoot, "FlourishStar", "flourish_star", 0, 0);
            _flourishStar.gameObject.SetActive(false);
            _wand.gameObject.SetActive(false);
            _card.gameObject.SetActive(false);
            _drum.gameObject.SetActive(false);
            _blindfold.gameObject.SetActive(false);
        }

        private void BuildAudience()
        {
            string[] names = { "center", "left", "right" };
            for (int group = 0; group < Groups.Length; group++)
            {
                Layer(_stage, "Seats_" + names[group], "audience/seats_" + names[group]);
                for (int i = 0; i < Groups[group].Length; i++)
                {
                    int id = Groups[group][i];
                    var position = PatronPositions[id];
                    var root = L0UI.Local(_stage, "PatronOpacity_" + id, 0, 0, 1100, 510);
                    var opacity = root.gameObject.GetOrAdd<CanvasGroup>();
                    var exit = L0UI.Local(root, "PatronExit_" + id, 0, 0, 1100, 510);
                    SetStagePivot(exit, position.x, position.y);
                    var stride = L0UI.Local(exit, "PatronStride", 0, 0, 1100, 510);
                    SetStagePivot(stride, position.x, position.y);
                    var p = new Patron { id = id, index = i, group = group, x = position.x, y = position.y,
                        facing = group == 1 ? -1 : 1, root = root, opacity = opacity, exit = exit, stride = stride };
                    p.opacityFade.Reset(PatronOpacityTarget(_act, i));
                    p.opacity.alpha = p.opacityFade.Value(_time);
                    p.feet = PatronLayer(stride, id, "feet");
                    p.scuff = PatronLayer(stride, id, "scuff");
                    p.scuffInitial = p.scuff.rectTransform.anchoredPosition;
                    p.body = L0UI.Local(stride, "BodyPose", 0, 0, 1100, 510);
                    SetStagePivot(p.body, position.x, position.y);
                    PatronLayer(p.body, id, "body");
                    p.idleEyes = PatronLayer(p.body, id, "eyes_idle");
                    p.pleasedEyes = PatronLayer(p.body, id, "eyes_pleased");
                    p.booEyes = PatronLayer(p.body, id, "eyes_boo");
                    p.smile = PatronLayer(p.body, id, "mouth_smile");
                    p.pleasedMouth = PatronLayer(p.body, id, "mouth_pleased");
                    p.booMouth = PatronLayer(p.body, id, "mouth_boo");
                    p.leftPaw = PatronLayer(p.body, id, "paw_left").rectTransform;
                    p.rightPaw = PatronLayer(p.body, id, "paw_right").rectTransform;
                    SetPatronPawPivot(p.leftPaw, id, "left");
                    SetPatronPawPivot(p.rightPaw, id, "right");
                    p.leftPawInitial = p.leftPaw.anchoredPosition;
                    p.rightPawInitial = p.rightPaw.anchoredPosition;
                    p.applause = PatronLayer(root, id, "applause");
                    p.dismay = PatronLayer(root, id, "dismay");
                    _patrons.Add(p);
                }
            }
            UpdatePatrons();
        }

        private static float PatronOpacityTarget(int act, int index)
            => act == 0 && index % 2 == 0 ? .36f : act == 1 && index % 3 == 0 ? .82f : .95f;

        private void BuildCurtain()
        {
            _curtainRoot = L0UI.Local(_stage, "CurtainCall", 0, 0, 1100, 510);
            _curtainLight = Layer(_curtainRoot, "Light", "curtain/light");
            _curtainMagicianEnter = L0UI.Local(_curtainRoot, "MagicianEnter", 0, 0, 1100, 510);
            SetStagePivot(_curtainMagicianEnter, 459f, 387f);
            _curtainMagicianAlpha = _curtainMagicianEnter.gameObject.GetOrAdd<CanvasGroup>();
            Layer(_curtainMagicianEnter, "Legs", "curtain/magician");
            _curtainMagicianBow = L0UI.Local(_curtainMagicianEnter, "MagicianBow", 0, 0, 1100, 510);
            SetStagePivot(_curtainMagicianBow, 459f, 332f);
            Layer(_curtainMagicianBow, "Body", "curtain/magician_bow");
            _curtainMagicianEyes = Layer(_curtainMagicianBow, "Eyes", "curtain/magician_eyes");
            _curtainMagicianBowEyes = Layer(_curtainMagicianBow, "BowEyes", "curtain/magician_bow_eyes");
            Layer(_curtainRoot, "RabbitShadow", "curtain/rabbit_shadow");
            _curtainRabbitEnter = L0UI.Local(_curtainRoot, "RabbitEnter", 0, 0, 1100, 510);
            SetStagePivot(_curtainRabbitEnter, 626f, 387f);
            _curtainRabbitAlpha = _curtainRabbitEnter.gameObject.GetOrAdd<CanvasGroup>();
            Layer(_curtainRabbitEnter, "Feet", "curtain/rabbit");
            _curtainRabbitBow = L0UI.Local(_curtainRabbitEnter, "RabbitBow", 0, 0, 1100, 510);
            SetStagePivot(_curtainRabbitBow, 626f, 379f);
            Layer(_curtainRabbitBow, "Body", "curtain/rabbit_bow");
            _curtainRabbitEyes = Layer(_curtainRabbitBow, "Eyes", "curtain/rabbit_eyes");
            _curtainRoot.gameObject.SetActive(false);
        }

        private Image PatronLayer(Transform parent, int id, string part)
            => Layer(parent, part, "audience/" + id + "_" + part);

        private void SetPatronPawPivot(RectTransform paw, int id, string side)
        {
            string key = "magic/audience/" + id + "_paw_" + side;
            if (!_pivots.TryGetValue(key, out var pivot)) throw new InvalidOperationException("Missing Magic source pivot " + key);
            SetLayerPivot(paw, _layout[key], pivot.x, pivot.y);
        }

        private RectTransform ActorContainer(Transform parent, string name)
        {
            var rt = L0UI.Local(parent, name, 0, 0, 180, 230);
            SetActorPivot(rt, 0, 0);
            return rt;
        }

        private Image ActorPart(Transform parent, string name, string key, float pivotX, float pivotY)
        {
            var image = L0UI.LImg(parent, name, 0, 0, 180, 230, Color.white);
            image.sprite = _ctx.Sprite("png.native.magic.actor." + key);
            if (image.sprite == null) throw new InvalidOperationException("Missing Magic actor layer " + key);
            image.preserveAspect = false;
            SetActorPivot(image.rectTransform, pivotX, pivotY);
            return image;
        }

        private Image Layer(Transform parent, string name, string key, LayerRect parentLayout = null)
        {
            var path = "magic/" + key;
            if (!_layout.TryGetValue(path, out var rect)) throw new InvalidOperationException("Missing Magic geometry " + path);
            var image = L0UI.LImg(parent, name, rect.x - (parentLayout?.x ?? 0), rect.y - (parentLayout?.y ?? 0),
                rect.width, rect.height, Color.white);
            image.sprite = _ctx.Sprite("png.native." + path.Replace('/', '.'));
            if (image.sprite == null) throw new InvalidOperationException("Missing Magic native sprite " + path);
            image.preserveAspect = false;
            return image;
        }

        private static void SetPivot(RectTransform rt, Vector2 pivot)
        {
            var delta = pivot - rt.pivot;
            rt.pivot = pivot;
            rt.anchoredPosition += Vector2.Scale(rt.sizeDelta, delta);
        }

        private static void SetActorPivot(RectTransform rt, float x, float y)
            => SetPivot(rt, new Vector2((x + 92f) / 180f, 1f - (y + 222f) / 230f));

        private static void SetStagePivot(RectTransform rt, float x, float y)
            => SetPivot(rt, new Vector2(x / 1100f, 1f - y / 510f));

        private static void SetLayerPivot(RectTransform rt, LayerRect bounds, float x, float y)
            => SetPivot(rt, new Vector2((x - bounds.x) / bounds.width, 1f - (y - bounds.y) / bounds.height));

        public void StartStage() => _running = true;
        public void SetPaused(bool paused) => _paused = paused;

        public void SetAct(int act)
        {
            int next = Mathf.Clamp(act, 0, 3);
            if (_act == next && _background[0] != null)
            {
                ApplyActPalette();
                return;
            }
            bool keep = _act != 0 && next != 0;
            _act = next;
            _actAt = _time;
            foreach (var patron in _patrons)
                patron.opacityFade.Set(_time, PatronOpacityTarget(_act, patron.index), .35f);
            ResetScene(keep);
            ApplyActPalette();
        }

        private void ApplyActPalette()
        {
            for (int i = 0; i < 4; i++)
            {
                _background[i].gameObject.SetActive(i == _act);
                _floor[i].gameObject.SetActive(i == _act);
                _curtains[i].gameObject.SetActive(i == _act);
            }
            foreach (var accompanist in _accompanists) accompanist.gameObject.SetActive(_act == 3 && !_solo);
            _lamps.color = L0Colors.Hex(_act == 0 ? "#e6bd81" : _act == 3 ? "#c3f1f0" : "#ffe4a5");
            var halo = L0Colors.Hex(_act == 0 ? "#e6bd81" : _act == 3 ? "#c3f1f0" : "#ffec98");
            halo.a = _act == 0 ? .16f : .34f;
            foreach (var lamp in _lampHalos) lamp.color = halo;
            _chair.gameObject.SetActive(_act != 1);
            _chairSeat.gameObject.SetActive(_act != 1);
            _boxFade.Reset(BoxAlphaTarget());
            _boxAlpha.alpha = _boxFade.Value(_time);
            SetLightTargets(.45f);
        }

        public void ResetScene(bool keepPosition = false)
        {
            _demo = _demoActive = _demoProp = false;
            _action = "idle";
            _performance = false;
            _reaction = "idle";
            _seated = false;
            _velocity = _lift = 0f;
            _move = false;
            _brakeUntil = 0f;
            _landingAt = -1f;
            _curtainAt = -1f;
            _flourish = 0;
            _flourishPhase = -1;
            _flourishImpact = null;
            _starAt = -1f;
            _throwAt = -1f;
            _throwRelease = null;
            _phraseAt = -1f;
            _cueRoot.gameObject.SetActive(false);
            _phraseRoot.gameObject.SetActive(false);
            _wand.gameObject.SetActive(false);
            _card.gameObject.SetActive(false);
            _flourishStar.gameObject.SetActive(false);
            _boxGlow.gameObject.SetActive(true);
            _boxMagic.gameObject.SetActive(true);
            if (_curtainRoot != null) _curtainRoot.gameObject.SetActive(false);
            _performerAlpha.alpha = 1f;
            _performerFade.Reset(1f);
            _shadow.gameObject.SetActive(true);
            if (!keepPosition) _facing = 1f;
            _x = keepPosition ? Mathf.Min(_x, RightBoundary) : _act >= 2 ? 351f : 520f;
            _boxOpen = false;
            _boxContactPending = false;
            _boxPhrase = _boxPerformance = false;
            _boxLightFade.Reset(0f);
            _boxFade.Set(_time, BoxAlphaTarget(), .125f);
            _lidAngle = 0f;
            _rabbitOffset = 148f;
            _boxStarted = -1f;
            UpdateBox();
            UpdatePose();
            UpdateActorPosition();
            SetLightTargets(.125f);
        }

        public void SetAudience(int count)
        {
            int next = Mathf.Clamp(count, 0, 3);
            for (int i = 0; i < 3; i++)
                _audienceExit[i] = i < next ? -1f : i < _audience ? _time : _audienceExit[i];
            _audience = next;
            UpdatePatrons();
            SetLightTargets(.55f);
        }

        public void SetDemoSpotlight(bool? active, string action = null)
        {
            _demo = active.HasValue;
            _demoActive = active == true;
            _demoProp = active == true && (action == "open" || action == "close");
            _performerFade.Set(_time, _demo && (!_demoActive || _demoProp) ? .63f : 1f, .125f);
            _boxFade.Set(_time, BoxAlphaTarget(), .125f);
            _boxLightFade.Set(_time, _boxOpen && (!_demo || _demoProp) ? 1f : 0f, .28f);
            SetLightTargets(.125f);
        }

        public void SetSolo(bool solo)
        {
            _solo = solo;
            foreach (var accompanist in _accompanists) accompanist.gameObject.SetActive(_act == 3 && !solo);
            _boxFade.Reset(BoxAlphaTarget());
            _boxAlpha.alpha = _boxFade.Value(_time);
        }

        private float BoxAlphaTarget()
        {
            if (_act == 1 || _solo) return 0f;
            if (_curtainAt >= 0f) return .52f;
            return _demo && !_demoProp ? .64f : 1f;
        }

        public void SetBlindfold(bool enabled)
        {
            if (_blindfoldEnabled == enabled) return;
            _blindfoldEnabled = enabled;
            _blindfoldAt = _time;
            _blindfoldAlphaFrom = _blindfoldAlpha;
            _blindfoldYFrom = _blindfoldY;
            _blindfold.gameObject.SetActive(true);
        }

        public void React(string reaction)
        {
            _reaction = reaction;
            _reactionAt = _time;
            float duration = reaction == "approve" ? .34f : reaction == "cheer" ? 1.06f :
                reaction == "boo" ? .92f : 2.85f;
            _reactionEnd = _time + duration;
            UpdatePatrons();
        }

        public void Bow(L0BeatInfo beat, long bowBeat)
        {
            if (!_running || _curtainAt >= 0f) return;
            SetDemoSpotlight(null);
            _move = false;
            _velocity = _lift = 0f;
            _action = "idle";
            SetBlindfold(false);
            _curtainAt = _time;
            _curtainLength = 2f * Mathf.Max(.625f, (bowBeat - beat.beat) * .625f);
            _curtainFrom = _x - 459f;
            _performerAlpha.alpha = 0f;
            _performerFade.Reset(0f);
            _shadow.gameObject.SetActive(false);
            _curtainRoot.gameObject.SetActive(true);
            _boxFade.Reset(BoxAlphaTarget());
            _boxAlpha.alpha = _boxFade.Value(_time);
            _boxGlow.gameObject.SetActive(false);
            _boxMagic.gameObject.SetActive(false);
            SetLightTargets(.12f);
            UpdateCurtain();
        }

        public float VanishCue(Action impact)
        {
            _flourish = 1;
            _flourishAt = _time;
            _flourishPhase = -1;
            _flourishImpact = impact;
            _action = "idle";
            _seated = false;
            _facing = _x > 520f ? -1f : 1f;
            _wand.gameObject.SetActive(true);
            _wand.localRotation = Quaternion.Euler(0, 0, -13f);
            MoveTo(520f, .58125f, false, false, 0f);
            return 5f;
        }

        public float PrepareDemonstration()
        {
            _flourish = 2;
            _flourishAt = _time;
            _starAt = _time + .16f;
            _wand.localRotation = Quaternion.identity;
            _wand.gameObject.SetActive(true);
            return .54f;
        }

        public float ThrowCard(Action release)
        {
            _throwAt = _motionTime;
            _throwFacing = _facing;
            _facing = 1f;
            _throwRelease = release;
            _throwReleased = false;
            _card.gameObject.SetActive(true);
            return .4f;
        }

        public Vector2 ThrowOrigin(RectTransform relativeTo)
        {
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? 14.833334f : 82f;
                float y = (i & 2) == 0 ? -106.745308f : -73.875f;
                var local = new Vector3((x - 18f) * 2f, -(y + 92f) * 2f, 0f) * L0UI.Scale;
                Vector3 point = relativeTo.InverseTransformPoint(_frontArm.TransformPoint(local));
                minX = Mathf.Min(minX, point.x);
                maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y);
                maxY = Mathf.Max(maxY, point.y);
            }
            return new Vector2(Mathf.Lerp(minX, maxX, .82f), Mathf.Lerp(maxY, minY, .35f));
        }

        public void HitPhrase(bool closing)
        {
            _phraseAt = _time;
            _phraseLength = (closing ? 2.304f : 1.344f) * .625f;
            _phraseX = _x;
            _phraseRoot.gameObject.SetActive(true);
            if (!closing) React("cheer");
        }

        public void Pulse(L0BeatInfo beat)
        {
            if (_act == 0 || _curtainAt >= 0f || _demo) return;
            _beatAt = _time;
            _beatNumber = beat.beat;
            _beatDownbeat = beat.downbeat;
            for (int i = 0; i < _lampAt.Length; i++)
            {
                if ((i + Mathf.Abs((int)(beat.beat % 4))) % 4 != 0 && !beat.downbeat) continue;
                _lampAt[i] = _time;
                _lampStart[i] = beat.downbeat ? (_act == 1 ? .72f : _act == 2 ? .82f : .96f) : _act == 3 ? .76f : .65f;
                _lampDuration[i] = (beat.downbeat ? .76f : .52f) * .625f;
            }
        }

        public void Command(string action, bool phrase = false, bool performance = false, L0BeatInfo? beat = null)
        {
            if (action == "open" || action == "close")
            {
                bool open = action == "open";
                if (_boxOpen == open) return;
                _boxOpen = open;
                _boxContactPending = true;
                _boxPhrase = phrase;
                _boxPerformance = performance;
                _boxStarted = _time;
                _lidFrom = _lidAngle;
                _rabbitFrom = _rabbitOffset;
                _boxLightFade.Set(_time, open && (!_demo || _demoProp) ? 1f : 0f, .28f);
                return;
            }
            if (action != "walk" && action != "run" && action != "stop" &&
                action != "sit" && action != "stand" && action != "play") return;
            string previous = _action;
            _action = action;
            _performance = performance;
            _actionAt = _motionTime;
            _move = false;
            _seated = false;
            _lift = 0f;
            _landingAt = -1f;
            if (action == "sit")
            {
                _facing = 1f;
                bool far = Mathf.Abs(306f - _x) > 8f;
                if (performance && far) _facing = 306f > _x ? 1f : -1f;
                float duration = performance ? (far ? .9375f : .625f) : _demoActive ? .46875f : .47f;
                if (!performance && phrase && !_demoActive) { _x = 306f; Land(); }
                else MoveTo(306f, duration, true, performance && far, performance ? .5f : .37f);
            }
            else if (action == "stand" && previous == "sit")
            {
                if (performance) MoveTo(306f + _facing * 48f, .3125f, false, true, 0f, .625f);
                else { _facing = 1f; MoveTo(369f, .265f, false, false, 0f); }
            }
            if (action != "walk" && action != "run" && action != "stop") _velocity = 0f;
            if (action == "stop")
            {
                if (performance && beat.HasValue)
                    MoveTo(Mathf.Clamp(_x + _velocity * .3125f / 3f, 176f, RightBoundary), .3125f, false, false, 0f);
                _brakeUntil = _motionTime + (performance ? .625f : .46875f);
            }
            UpdatePose();
        }

        private float RightBoundary => _act >= 2 ? 461f : 921f;

        private void MoveTo(float x, float duration, bool seated, bool steps, float hopStart, float wait = 0f)
        {
            _velocity = 0f;
            _move = true;
            _moveFrom = _x;
            _moveTo = x;
            _moveStart = _motionTime + wait;
            _moveDuration = duration;
            _moveSeated = seated;
            _moveSteps = steps;
            _hopStart = hopStart;
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        public void Advance(float unscaledDelta)
        {
            if (!_running || _paused || unscaledDelta <= 0f) return;
            float delta = unscaledDelta;
            _time += delta;
            _performerAlpha.alpha = _performerFade.Value(_time);
            _boxAlpha.alpha = _boxFade.Value(_time);
            if (!_demo || (_demoActive && !_demoProp)) _motionTime += delta;
            if (_reaction != "idle" && _time >= _reactionEnd) { _reaction = "idle"; UpdatePatrons(); }
            UpdateActor(Mathf.Min(delta, .038f));
            UpdateBox();
            UpdateBlindfold();
            UpdatePatrons();
            UpdatePose();
            UpdateActorPosition();
            UpdateCurtain();
            UpdateLighting();
            UpdateEffects();
        }

        private void SetLightTargets(float duration)
        {
            if (_focusShade == null) return;
            bool focus = !_demo && _curtainAt < 0f;
            _focusShadeFade.Set(_time, focus ? _audience == 0 ? .89f : _audience == 1 ? .77f : 0f : 0f, duration);
            _focusBeamFade.Set(_time, focus && _audience == 1 ? 1f : 0f, duration);
            _demoShadeFade.Set(_time, _demo ? .55f : 0f, duration);
            _demoBeamFade.Set(_time, _demo && _demoActive ? 1f : 0f, duration);
            _spotFade.Set(_time, _demo ? 0f : _curtainAt >= 0f ? .26f : _audience == 1 ? .38f : 1f, duration);
            _centerFade.Set(_time, _demo ? 0f : .76f, duration);
            _sideFade.Set(_time, _act != 3 || _demo ? 0f :
                _curtainAt >= 0f ? .052f : _audience == 1 ? .06536f : .172f, duration);
        }

        private void UpdateLighting()
        {
            if (_focusShade == null) return;
            _focusShade.Set(L0MagicLightGraphic.Kind.FocusShade, _x);
            _focusBeam.Set(L0MagicLightGraphic.Kind.FocusBeam, _x);
            _demoBeam.Set(L0MagicLightGraphic.Kind.DemoBeam, _demoProp ? 770f : _x);
            _focusShade.color = new Color(1f, 1f, 1f, _focusShadeFade.Value(_time));
            _focusBeam.color = new Color(1f, 1f, 1f, _focusBeamFade.Value(_time));
            _demoBeam.color = new Color(1f, 1f, 1f, _demoBeamFade.Value(_time));
            var shade = L0Colors.Hex("#251734");
            shade.a = _demoShadeFade.Value(_time);
            _demoShade.color = shade;
            float spot = _spotFade.Value(_time);
            float left = _act == 0 ? 0f : _act == 3 ? .89f : .75f;
            float right = _act == 2 ? .72f : _act == 3 ? .77f : 0f;
            _spots[0].color = new Color(1f, 1f, 1f, left * spot);
            _spots[1].color = new Color(1f, 1f, 1f, right * spot);
            _centerLight.color = new Color(1f, 1f, 1f, _centerFade.Value(_time));
            float beatElapsed = _time - _beatAt;
            if (_beatAt >= 0f && _beatDownbeat && _audience != 1 && beatElapsed < .575f && !_demo)
            {
                float p = Bezier(beatElapsed / .575f, .14f, .47f, .28f, 1f);
                float alpha = Mathf.Lerp(1f, .76f, p) * _centerFade.Value(_time) / .76f;
                _centerLight.color = new Color(1f, 1f, 1f, alpha);
            }
            float side = _sideFade.Value(_time);
            foreach (var beam in _sideBeams) beam.color = new Color(1f, 1f, 1f, side);
        }

        private void UpdateActor(float delta)
        {
            if ((_demo && (!_demoActive || _demoProp)) || _throwAt >= 0f) return;
            if (_move)
            {
                float progress = Mathf.Clamp01((_motionTime - _moveStart) / _moveDuration);
                float eased = _moveSteps ? progress * progress * (3f - 2f * progress) :
                    1f - Mathf.Pow(1f - progress, 3f);
                _x = Mathf.LerpUnclamped(_moveFrom, _moveTo, eased);
                _lift = _moveSeated && progress > _hopStart && progress < 1f
                    ? Mathf.Pow(Mathf.Sin(Mathf.PI * (progress - _hopStart) / (1f - _hopStart)), .82f) * 38f : 0f;
                if (progress >= 1f)
                {
                    _move = false;
                    if (_moveSeated) Land();
                    _lift = 0f;
                }
            }
            else
            {
                float speed = _action == "walk" ? 124.8f : _action == "run" ? 307.2f : 0f;
                if (speed > 0f || Mathf.Abs(_velocity) > 1f)
                {
                    _velocity += (speed * _facing - _velocity) * Mathf.Min(1f, delta * (speed > 0f ? 13f : 12f));
                    _x += _velocity * delta;
                    if (_x < 176f || _x > RightBoundary)
                    {
                        _x = Mathf.Clamp(_x, 176f, RightBoundary);
                        if (speed > 0f) { _facing *= -1f; _velocity = speed * _facing * .55f; }
                        else _velocity = 0f;
                    }
                }
            }
        }

        private void UpdateActorPosition()
        {
            if (_performer == null) return;
            _performer.anchoredPosition = new Vector2(_x * L0UI.Scale, -(_lift > 0f ? 387f - _lift : 387f) * L0UI.Scale);
            _shadow.anchoredPosition = new Vector2(_x * L0UI.Scale, -390f * L0UI.Scale);
            _shadow.localScale = new Vector3(1f - _lift * .012f, 1f, 1f);
            _facingRoot.localScale = new Vector3(_facing, 1f, 1f);
        }

        private void UpdateBox()
        {
            if (_lid == null) return;
            if (_boxStarted >= 0f)
            {
                float elapsed = _time - _boxStarted;
                float lidDuration = _boxPhrase ? _boxPerformance ? .425f :
                    (_boxOpen ? .175f : .148125f) : (_boxOpen ? .26f : .186f);
                float lidDelay = _boxOpen ? 0f : _boxPhrase ? _boxPerformance ? .35f : .148125f : .196f;
                float rabbitDuration = _boxPhrase ? _boxPerformance ? (_boxOpen ? .45f : .3875f) :
                    (_boxOpen ? .2125f : .13625f) : (_boxOpen ? .246f : .19f);
                float rabbitDelay = _boxOpen ? _boxPhrase ? _boxPerformance ? .2625f : .045f : .056f : 0f;
                if (_boxContactPending && elapsed >= (_boxOpen ? rabbitDelay : lidDelay + lidDuration))
                {
                    _boxContactPending = false;
                    Contact?.Invoke(_boxOpen ? "rabbitPop" : "boxLatch");
                }
                float lidT = Mathf.Clamp01((elapsed - lidDelay) / lidDuration);
                float rabbitT = Mathf.Clamp01((elapsed - rabbitDelay) / rabbitDuration);
                float lidEase = _boxPhrase
                    ? _boxPerformance
                        ? _boxOpen ? Bezier(lidT, .28f, .76f, .34f, 1f) : Bezier(lidT, .39f, .08f, .63f, 1f)
                        : _boxOpen ? Bezier(lidT, .18f, .87f, .31f, 1.14f) : Bezier(lidT, .33f, .12f, .72f, .93f)
                    : _boxOpen ? Bezier(lidT, .2f, .83f, .31f, 1.12f) : Bezier(lidT, .35f, .15f, .62f, .95f);
                float rabbitEase = _boxPhrase
                    ? _boxPerformance
                        ? _boxOpen ? Bezier(rabbitT, .21f, .68f, .36f, 1.09f) : Bezier(rabbitT, .35f, .04f, .57f, .94f)
                        : _boxOpen ? Bezier(rabbitT, .18f, .75f, .38f, 1.26f) : Bezier(rabbitT, .26f, .05f, .56f, .94f)
                    : _boxOpen ? Bezier(rabbitT, .19f, .75f, .38f, 1.28f) : Bezier(rabbitT, .32f, .03f, .6f, .82f);
                _lidAngle = Mathf.LerpUnclamped(_lidFrom, _boxOpen ? -83f : 0f,
                    lidEase);
                _rabbitOffset = Mathf.LerpUnclamped(_rabbitFrom, _boxOpen ? 0f : 148f,
                    rabbitEase);
            }
            _lid.localRotation = Quaternion.Euler(0, 0, -_lidAngle);
            _rabbit.anchoredPosition = _rabbitInitial + Vector2.down * (_rabbitOffset * L0UI.Scale);
            _boxGlow.color = new Color(1, 1, 1, _boxLightFade.Value(_time));
            bool rising = _boxOpen && (!_demo || _demoProp) && _boxStarted >= 0f;
            float rise = rising ? Bezier(Mathf.Clamp01((_time - _boxStarted) / .95f), .2f, .72f, .34f, 1.17f) : 1f;
            _boxMagic.color = new Color(1, 1, 1, rising ? Mathf.LerpUnclamped(.05f, 1f, rise) : _boxLightFade.Value(_time));
            _boxMagic.rectTransform.anchoredPosition = _boxMagicInitial + Vector2.down * (36f * (1f - rise) * L0UI.Scale);
            _boxMagic.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(.65f, 1f, rise);
        }

        private void UpdatePose()
        {
            if (_frontLeg == null) return;
            bool moving = _action == "walk" || _action == "run";
            float moveProgress = _move ? Mathf.Clamp01((_motionTime - _moveStart) / _moveDuration) : 0f;
            bool approach = _move && _moveSteps && _motionTime >= _moveStart &&
                (!_moveSeated || moveProgress < _hopStart);
            bool flourishTravel = _flourish == 1 && (_flourishPhase == 0 || _flourishPhase == 4);
            bool gaitActive = moving || approach || flourishTravel;
            float step = _action == "run" || approach || flourishTravel ? (_performance || _act > 0 ? .3125f : .335f) :
                (_performance || _act > 0 ? .625f : .71f);
            float elapsed = Mathf.Max(0f, _motionTime - (approach ? _moveStart : _actionAt));
            float cycle = moving ? Mathf.Repeat(elapsed / step, 2f) : 0f;
            if (approach || flourishTravel) cycle = Mathf.Repeat(elapsed / step, 2f);
            float part = cycle <= 1f ? cycle : 2f - cycle;
            float ease = Bezier(part, .42f, 0f, .58f, 1f);
            float front = gaitActive ? Mathf.Lerp(-30f, 31f, ease) : 0f;
            float back = gaitActive ? Mathf.Lerp(31f, -30f, ease) : 0f;
            _frontLeg.localRotation = Quaternion.Euler(0, 0, -front);
            _backLeg.localRotation = Quaternion.Euler(0, 0, -back);
            float frontArm = moving ? Mathf.Lerp(19f, -23f, ease) : 0f;
            float backArm = moving ? Mathf.Lerp(-23f, 19f, ease) : 0f;
            if (moving && _action == "walk" && _act >= 2) frontArm = Mathf.Lerp(-50f, -105f, ease);
            _frontArm.localRotation = Quaternion.Euler(0, 0, -frontArm);
            _backArm.localRotation = Quaternion.Euler(0, 0, -backArm);
            float gaitPhase = Mathf.Repeat(elapsed / step, 1f);
            float gait = !gaitActive ? 0f : gaitPhase <= .5f
                ? 7f * Bezier(gaitPhase * 2f, .42f, 0f, .58f, 1f)
                : 7f * (1f - Bezier((gaitPhase - .5f) * 2f, .42f, 0f, .58f, 1f));
            _motion.anchoredPosition = _motionInitial + Vector2.up * (gait * L0UI.Scale);
            _motion.localRotation = Quaternion.Euler(0f, 0f, _action == "run" ? -9f * _facing : 0f);
            _motion.localScale = Vector3.one;
            _ready.anchoredPosition = _readyInitial;
            _ready.localRotation = Quaternion.identity;
            _ready.localScale = Vector3.one;
            _breath.anchoredPosition = _breathInitial;
            _breath.localRotation = Quaternion.identity;
            _breath.localScale = Vector3.one;
            if (_act > 0 && !moving)
            {
                float breath = Mathf.Repeat((_time - _actAt) / 1.875f, 1f);
                float y = _seated
                    ? Keyframes(breath, 0f, .45f, -1.6f, 1f, 0f, 0f, .42f, 0f, .58f, 1f)
                    : Keyframes(breath, 0f, .4f, -3f, .72f, 0f, 0f, .42f, 0f, .58f, 1f);
                float angle = _seated
                    ? Keyframes(breath, 0f, .45f, -.8f, 1f, 0f, 0f, .42f, 0f, .58f, 1f)
                    : Keyframes(breath, 0f, .4f, -1.4f, .72f, 1f, 0f, .42f, 0f, .58f, 1f);
                float sy = _seated
                    ? Keyframes(breath, 1f, .45f, 1.006f, 1f, 1f, 1f, .42f, 0f, .58f, 1f)
                    : Keyframes(breath, 1f, .4f, 1.009f, .72f, .994f, 1f, .42f, 0f, .58f, 1f);
                _breath.anchoredPosition = _breathInitial + Vector2.down * (y * L0UI.Scale);
                _breath.localRotation = Quaternion.Euler(0, 0, -angle);
                _breath.localScale = new Vector3(1f, sy, 1f);
            }
            _beat.anchoredPosition = _beatInitial;
            _beat.localScale = Vector3.one;
            if (_action == "sit" && !_seated && _lift <= 0f && !approach)
            {
                float crouch = Bezier(Mathf.Clamp01(elapsed / .174f), .42f, 0f, .58f, 1f);
                _motion.anchoredPosition = _motionInitial + Vector2.down * (5f * crouch * L0UI.Scale);
                _motion.localScale = new Vector3(Mathf.Lerp(1f, 1.035f, crouch), Mathf.Lerp(1f, .944f, crouch), 1f);
            }
            if (_action == "stand")
            {
                float duration = _performance ? .46875f : .42f;
                float t = Mathf.Clamp01(elapsed / duration);
                if (_performance && t < 1f)
                {
                    float y = Keyframes(t, 8f, 1f / 3f, 9f, 2f / 3f, -4f, 0f, .42f, 0f, .58f, 1f);
                    float sy = Keyframes(t, .94f, 1f / 3f, .92f, 2f / 3f, 1.025f, 1f, .42f, 0f, .58f, 1f);
                    _ready.anchoredPosition = _readyInitial + Vector2.down * (y * L0UI.Scale);
                    _ready.localScale = new Vector3(1f, sy, 1f);
                }
                else if (!_performance && t < 1f)
                {
                    float y = t <= .5f ? Mathf.Lerp(5f, -4f, Bezier(t * 2f, 0f, 0f, .58f, 1f)) :
                        Mathf.Lerp(-4f, 0f, Bezier((t - .5f) * 2f, 0f, 0f, .58f, 1f));
                    float sy = t <= .5f ? Mathf.Lerp(.94f, 1.025f, Bezier(t * 2f, 0f, 0f, .58f, 1f)) :
                        Mathf.Lerp(1.025f, 1f, Bezier((t - .5f) * 2f, 0f, 0f, .58f, 1f));
                    _motion.anchoredPosition = _motionInitial + Vector2.down * (y * L0UI.Scale);
                    _motion.localScale = new Vector3(1f, sy, 1f);
                }
            }
            float beatElapsed = _time - _beatAt;
            bool beatPose = _beatAt >= 0f && !moving && !_demo &&
                !(_performance && (_move || _motionTime < _brakeUntil || _motionTime - _landingAt < .2875f));
            float beatDuration = (_seated ? .49f : .66f) * .625f;
            if (beatPose && beatElapsed >= 0f && beatElapsed < beatDuration)
            {
                float t = beatElapsed / beatDuration;
                float jump = _seated ? 2f : _act + (_beatDownbeat ? 4f : 2f);
                float sx = t < .38f ? Mathf.Lerp(1.016f, .997f, Bezier(t / .38f, .14f, .47f, .28f, 1f)) :
                    Mathf.Lerp(.997f, 1f, Bezier((t - .38f) / .62f, .14f, .47f, .28f, 1f));
                float sy = t < .38f ? Mathf.Lerp(.974f, 1.012f, Bezier(t / .38f, .14f, .47f, .28f, 1f)) :
                    Mathf.Lerp(1.012f, 1f, Bezier((t - .38f) / .62f, .14f, .47f, .28f, 1f));
                float lift = t < .38f ? Mathf.Lerp(0f, jump, Bezier(t / .38f, .14f, .47f, .28f, 1f)) :
                    Mathf.Lerp(jump, 0f, Bezier((t - .38f) / .62f, .14f, .47f, .28f, 1f));
                _beat.localScale = new Vector3(sx, sy, 1f);
                _beat.anchoredPosition = _beatInitial + Vector2.up * (lift * L0UI.Scale);
            }
            _hat.anchoredPosition = _hatInitial;
            _hat.localRotation = Quaternion.identity;
            if (_action == "stop" && _motionTime < _brakeUntil)
            {
                float duration = _brakeUntil - _actionAt;
                float t = Mathf.Clamp01(elapsed / duration);
                float sway = 9f * _facing;
                float angle = _act >= 2
                    ? Keyframes(t, 7f, .25f, -1.45f * sway, .63f, .64f * sway, 0f, .2f, .82f, .35f, 1.04f)
                    : Keyframes(t, 0f, .31f, -.95f * sway, .65f, .28f * sway, 0f, .2f, .82f, .35f, 1.04f);
                float sx = _act >= 2
                    ? Keyframes(t, 1f, .25f, 1.07f, .63f, .98f, 1f, .2f, .82f, .35f, 1.04f)
                    : Keyframes(t, 1f, .31f, .99f, .65f, 1f, 1f, .2f, .82f, .35f, 1.04f);
                float sy = _act >= 2
                    ? Keyframes(t, 1f, .25f, .92f, .63f, 1.04f, 1f, .2f, .82f, .35f, 1.04f)
                    : Keyframes(t, 1f, .31f, .95f, .65f, 1f, 1f, .2f, .82f, .35f, 1.04f);
                _motion.localRotation = Quaternion.Euler(0, 0, -angle);
                _motion.localScale = new Vector3(sx, sy, 1f);
                if (_act >= 2)
                {
                    float hatX = Keyframes(t, 0f, .27f, 4f, .63f, -3f, 0f, 0f, 0f, .58f, 1f);
                    float hatY = Keyframes(t, 0f, .27f, -13f, .63f, 1f, 0f, 0f, 0f, .58f, 1f);
                    float hatAngle = Keyframes(t, 0f, .27f, -7f, .63f, 4f, 0f, 0f, 0f, .58f, 1f);
                    _hat.anchoredPosition = _hatInitial + new Vector2(hatX, -hatY) * L0UI.Scale;
                    _hat.localRotation = Quaternion.Euler(0, 0, -hatAngle);
                }
            }
            float capeAngle = 0f;
            float capeScale = 1f;
            if (_action == "stop" && _motionTime < _brakeUntil)
            {
                float t = Mathf.Clamp01(elapsed / (_brakeUntil - _actionAt));
                capeAngle = Keyframes(t, 0f, .35f, -9f, .72f, 5f, 0f, 0f, 0f, .58f, 1f);
                capeScale = Keyframes(t, 1f, .35f, .98f, .72f, 1f, 1f, 0f, 0f, .58f, 1f);
            }
            else if (_action == "run")
            {
                float t = Mathf.Repeat(elapsed / (_performance ? .625f : .515f), 1f);
                capeAngle = Keyframes(t, 9f, .48f, 2f, 1f, 9f, 9f, .42f, 0f, .58f, 1f);
                capeScale = Keyframes(t, 1.13f, .48f, 1.08f, 1f, 1.13f, 1.13f, .42f, 0f, .58f, 1f);
            }
            else if (_act != 0)
            {
                float t = Mathf.Repeat(elapsed / (_action == "walk" ? .625f : 1.6f), 1f);
                capeAngle = Keyframes(t, 0f, .4f, -5.5f, .75f, 2f, 0f, .42f, 0f, .58f, 1f);
                capeScale = Keyframes(t, 1f, .4f, 1.045f, .75f, 1f, 1f, .42f, 0f, .58f, 1f);
            }
            var seatedOffset = _seated ? new Vector2(1f, -5f) * L0UI.Scale : Vector2.zero;
            _torso.anchoredPosition = _seatedPartInitial[0] + seatedOffset;
            _head.anchoredPosition = _seatedPartInitial[1] + seatedOffset;
            _backArm.anchoredPosition = _seatedPartInitial[2] + seatedOffset;
            _frontArm.anchoredPosition = _seatedPartInitial[3] + seatedOffset;
            _cape.anchoredPosition = _capeInitial + (_seated ? new Vector2(2f, -9f) * L0UI.Scale : Vector2.zero);
            _cape.localRotation = Quaternion.Euler(0, 0, -capeAngle + (_seated ? 8f : 0f));
            _cape.localScale = new Vector3(capeScale, 1f, 1f);
            if (_flourish == 1)
            {
                float t = _time - _flourishAt;
                if (t >= .625f && t < 3.125f)
                {
                    float p = (t - .625f) / 2.5f;
                    float a = Keyframes(p, 5f, .27f, -34f, .59f, -45f, -59f, .42f, 0f, .58f, 1f);
                    _frontArm.localRotation = Quaternion.Euler(0, 0, -a);
                    float angle = Keyframes(p, 0f, .3f, -4f, .7f, -2f, -1f, 0f, 0f, .58f, 1f);
                    float sx = Keyframes(p, 1f, .3f, 1.025f, .7f, 1.02f, 1.015f, 0f, 0f, .58f, 1f);
                    float sy = Keyframes(p, 1f, .3f, .95f, .7f, .99f, 1.023f, 0f, 0f, .58f, 1f);
                    _ready.localRotation = Quaternion.Euler(0, 0, -angle);
                    _ready.localScale = new Vector3(sx, sy, 1f);
                }
                else if (t >= 3.125f && t < 3.75f)
                {
                    _frontArm.localRotation = Quaternion.Euler(0, 0, 59f);
                    _ready.localRotation = Quaternion.Euler(0, 0, 1f);
                    _ready.localScale = new Vector3(1.015f, 1.023f, 1f);
                }
                else if (t >= 3.75f && t < 4.375f)
                {
                    float p = (t - 3.75f) / .625f;
                    float a = p < .36f ? -76f : p < .74f
                        ? Mathf.Lerp(-76f, -34f, Bezier((p - .36f) / .38f, .21f, .7f, .3f, 1f))
                        : Mathf.Lerp(-34f, 0f, Bezier((p - .74f) / .26f, .21f, .7f, .3f, 1f));
                    _frontArm.localRotation = Quaternion.Euler(0, 0, -a);
                    float angle = Keyframes(p, -3f, .26f, 2f, .74f, 0f, 0f, .42f, 0f, .58f, 1f);
                    float sx = Keyframes(p, 1.02f, .26f, 1.01f, .74f, 1.01f, 1f, .42f, 0f, .58f, 1f);
                    float sy = Keyframes(p, 1.05f, .26f, 1.032f, .74f, .98f, 1f, .42f, 0f, .58f, 1f);
                    _ready.localRotation = Quaternion.Euler(0, 0, -angle);
                    _ready.localScale = new Vector3(sx, sy, 1f);
                }
            }
            else if (_flourish == 2)
            {
                float t = Mathf.Clamp01((_time - _flourishAt) / .54f);
                float a = Keyframes(t, 0f, .28f, -96f, .65f, -29f, 0f, .42f, 0f, .58f, 1f);
                _frontArm.localRotation = Quaternion.Euler(0, 0, -a);
                float hat = Keyframes(t, 0f, .34f, -7f, .7f, 3f, 0f, .42f, 0f, .58f, 1f);
                float y = Keyframes(t, 0f, .34f, 2f, .7f, 0f, 0f, .42f, 0f, .58f, 1f);
                _hat.localRotation = Quaternion.Euler(0, 0, -hat);
                _hat.anchoredPosition = _hatInitial + Vector2.down * (y * L0UI.Scale);
            }
            if (_throwAt >= 0f)
            {
                float t = Mathf.Clamp01((_motionTime - _throwAt) / .4f);
                float a;
                if (t <= .32f) a = Mathf.Lerp(0f, -136f, Bezier(t / .32f, .32f, .11f, .38f, 1f));
                else if (t <= .4125f) a = Mathf.Lerp(-136f, -11f, Bezier((t - .32f) / .0925f, .32f, .11f, .38f, 1f));
                else if (t <= .62f) a = Mathf.Lerp(-11f, -19f, Bezier((t - .4125f) / .2075f, .32f, .11f, .38f, 1f));
                else a = Mathf.Lerp(-19f, 0f, Bezier((t - .62f) / .38f, .32f, .11f, .38f, 1f));
                _frontArm.localRotation = Quaternion.Euler(0, 0, -a);
                float bodyAngle = Keyframes(t, 0f, .28f, -7f, .43f, 8f, 0f, .28f, .13f, .35f, 1f);
                float bodyScale = Keyframes(t, 1f, .28f, .972f, .43f, 1.012f, 1f, .28f, .13f, .35f, 1f);
                if (t >= .43f && t <= .6f) { bodyAngle = 8f; bodyScale = 1.012f; }
                else if (t > .6f)
                {
                    float eased = Bezier((t - .6f) / .4f, .28f, .13f, .35f, 1f);
                    bodyAngle = Mathf.Lerp(8f, 0f, eased);
                    bodyScale = Mathf.Lerp(1.012f, 1f, eased);
                }
                _ready.localRotation = Quaternion.Euler(0, 0, -bodyAngle);
                _ready.localScale = new Vector3(1f, bodyScale, 1f);
            }
            if (_lift > 0f)
            {
                _motion.localScale = new Vector3(1.015f, .984f, 1f);
                _frontLeg.localRotation = Quaternion.Euler(0, 0, 24f);
                _backLeg.localRotation = Quaternion.Euler(0, 0, -22f);
                _frontArm.localRotation = Quaternion.Euler(0, 0, 34f);
            }
            float landing = _landingAt >= 0f ? _motionTime - _landingAt : float.PositiveInfinity;
            if (_seated && landing >= 0f && landing < .235f)
            {
                float t = landing / .235f;
                float sx = Keyframes(t, 1.035f, .38f, 1.045f, .7f, .98f, 1f, 0f, 0f, .58f, 1f);
                float sy = Keyframes(t, .96f, .38f, .925f, .7f, 1.02f, 1f, 0f, 0f, .58f, 1f);
                float y = Keyframes(t, 0f, .38f, 3f, .7f, 0f, 0f, 0f, 0f, .58f, 1f);
                _motion.localScale = new Vector3(sx, sy, 1f);
                _motion.anchoredPosition = _motionInitial + Vector2.down * (y * L0UI.Scale);
            }
            float chairT = Mathf.Clamp01(landing / .23f);
            float chairY = landing >= 0f && landing < .23f
                ? Keyframes(chairT, 0f, .3f, 3.5f, .68f, -1.5f, 0f, 0f, 0f, .58f, 1f) : 0f;
            _chairSeat.anchoredPosition = _chairSeatInitial + Vector2.down * (chairY * L0UI.Scale);
            bool touching = _act != 1 && landing >= 0f && landing < .27f;
            _chairTouch.gameObject.SetActive(touching);
            if (touching)
            {
                float t = Bezier(landing / .27f, 0f, 0f, .58f, 1f);
                _chairTouch.color = new Color(1f, 1f, 1f, 1f - t);
                _chairTouch.rectTransform.localScale = Vector3.one * Mathf.Lerp(.96f, 1.27f, t);
            }
            _frontLeg.gameObject.SetActive(!_seated);
            _backLeg.gameObject.SetActive(!_seated);
            _seatedLegs.gameObject.SetActive(_seated);
        }

        private void UpdateBlindfold()
        {
            if (_blindfoldAt < 0f) return;
            float elapsed = _time - _blindfoldAt;
            float alpha = Bezier(Mathf.Clamp01(elapsed / .14f), .25f, .1f, .25f, 1f);
            float move = Bezier(Mathf.Clamp01(elapsed / .18f), 0f, 0f, .58f, 1f);
            _blindfoldAlpha = Mathf.LerpUnclamped(_blindfoldAlphaFrom, _blindfoldEnabled ? 1f : 0f, alpha);
            _blindfoldY = Mathf.LerpUnclamped(_blindfoldYFrom, _blindfoldEnabled ? 0f : -5f, move);
            _blindfold.color = new Color(1f, 1f, 1f, _blindfoldAlpha);
            _blindfold.rectTransform.anchoredPosition = _blindfoldInitial + Vector2.down * (_blindfoldY * L0UI.Scale);
            if (elapsed >= .18f)
            {
                _blindfoldAt = -1f;
                if (!_blindfoldEnabled) _blindfold.gameObject.SetActive(false);
            }
        }

        private void Land()
        {
            _seated = true;
            _landingAt = _motionTime;
            Contact?.Invoke("chair");
        }

        private void UpdateEffects()
        {
            if (_flourish == 1)
            {
                float t = _time - _flourishAt;
                int phase = t < .625f ? 0 : t < 3.125f ? 1 : t < 3.75f ? 2 : t < 4.375f ? 3 : t < 5f ? 4 : 5;
                if (phase != _flourishPhase)
                {
                    _flourishPhase = phase;
                    bool visible = phase >= 1 && phase <= 3;
                    _cueRoot.gameObject.SetActive(visible || phase == 4);
                    _cueGroupFade.Set(_time, visible ? 1f : 0f, .52f);
                    _cueCurtainFade.Set(_time, phase == 1 ? .45f : phase == 2 ? .61f : phase == 3 ? .39f : 0f, .56f);
                    _cuePoolFade.Set(_time, visible ? .36f : 0f, .56f);
                    if (phase == 1) _facing = 1f;
                    if (phase == 3) { _starAt = _time; var impact = _flourishImpact; _flourishImpact = null; impact?.Invoke(); }
                    if (phase == 4 && _act >= 2) { _facing = -1f; MoveTo(351f, .58125f, false, false, 0f); }
                    if (phase == 5) { _flourish = 0; _wand.gameObject.SetActive(false); _cueRoot.gameObject.SetActive(false); }
                }
                if (phase >= 1 && phase <= 4)
                {
                    _cueAlpha.alpha = _cueGroupFade.Value(_time);
                    _cueCurtain.color = new Color(1f, 1f, 1f, _cueCurtainFade.Value(_time));
                    _cuePool.color = new Color(1f, 1f, 1f, _cuePoolFade.Value(_time));
                    float charge = Mathf.Clamp01((t - .625f) / 2.5f);
                    float aura = phase == 1 ? Keyframes(charge, .1f, .58f, .56f, 1f, .86f, .86f, .31f, .12f, .3f, 1f)
                        : phase == 2 ? .86f : phase == 3 ? 1f - Bezier((t - 3.75f) / .625f, 0f, 0f, .58f, 1f) : 0f;
                    float auraScale = phase == 1 ? Mathf.Lerp(.68f, 1f, Bezier(charge, .31f, .12f, .3f, 1f)) :
                        phase == 3 ? Mathf.Lerp(1.05f, 1.38f, Bezier((t - 3.75f) / .625f, 0f, 0f, .58f, 1f)) : 1f;
                    _cueAura.color = new Color(1f, 1f, 1f, aura);
                    _cueAura.rectTransform.localScale = Vector3.one * auraScale;
                    float orb = phase == 1 ? Keyframes(charge, 0f, .52f, .74f, 1f, 1f, 1f, .3f, .17f, .57f, 1f) : phase == 2 ? 1f : 0f;
                    _cueCharge.color = new Color(1f, 1f, 1f, orb);
                    _cueCharge.rectTransform.localScale = Vector3.one * Mathf.Lerp(.24f, 1f, Bezier(charge, .3f, .17f, .57f, 1f));
                    float bolt = phase == 3 ? Keyframes((t - 3.75f) / .625f, .97f, .26f, 1f, 1f, 0f, 0f, 0f, 0f, .58f, 1f) : 0f;
                    _cueBolt.color = new Color(1f, 1f, 1f, bolt);
                    for (int i = 0; i < _cueSparks.Length; i++)
                    {
                        float sparkTime = t - .625f - i * .112f;
                        bool active = (phase == 1 || phase == 2) && sparkTime >= 0f;
                        _cueSparks[i].gameObject.SetActive(active);
                        if (!active) continue;
                        float p = Mathf.Repeat(sparkTime / 1.625f, 1f);
                        float eased = Bezier(p, .42f, 0f, 1f, 1f);
                        float r = 126f + i % 5 * 28f;
                        float x = Mathf.Round(Mathf.Cos(i * 2.399f) * r);
                        float y = Mathf.Round(Mathf.Sin(i * 2.399f) * r * .62f);
                        _cueSparks[i].rectTransform.anchoredPosition = _cueSparkInitial[i] +
                            new Vector2(x, -y) * ((1f - eased) * L0UI.Scale);
                        _cueSparks[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(.48f, .15f, eased);
                        float sparkAlpha = Keyframes(p, 0f, .25f, .82f, .76f, .94f, 0f, .42f, 0f, 1f, 1f);
                        _cueSparks[i].color = new Color(1f, 1f, 1f, sparkAlpha);
                    }
                }
            }
            else if (_flourish == 2 && _time - _flourishAt >= .54f)
            {
                _flourish = 0;
                _wand.gameObject.SetActive(false);
            }
            if (_starAt >= 0f)
            {
                float elapsed = _time - _starAt;
                bool visible = elapsed >= 0f && elapsed < (_flourish == 2 ? .32f : .34f);
                _flourishStar.gameObject.SetActive(visible);
                if (visible)
                {
                    float t = elapsed / (_flourish == 2 ? .32f : .34f);
                    float scale = Keyframes(t, .59f, .29f, 1.12f, 1f, .85f, .85f, 0f, 0f, .58f, 1f);
                    float alpha = t < .29f ? Mathf.Lerp(.95f, 1f, t / .29f) : 1f - (t - .29f) / .71f;
                    _flourishStar.rectTransform.localScale = Vector3.one * scale;
                    _flourishStar.color = new Color(1f, 1f, 1f, alpha);
                }
                else if (elapsed >= .34f) _starAt = -1f;
            }
            if (_throwAt >= 0f)
            {
                float elapsed = _motionTime - _throwAt;
                if (!_throwReleased && elapsed >= .165f)
                {
                    _throwReleased = true;
                    _card.gameObject.SetActive(false);
                    var callback = _throwRelease;
                    _throwRelease = null;
                    callback?.Invoke();
                }
                if (elapsed >= .4f) { _throwAt = -1f; _facing = _throwFacing; }
            }
            if (_phraseAt >= 0f)
            {
                float t = (_time - _phraseAt) / _phraseLength;
                if (t >= 1f) { _phraseAt = -1f; _phraseRoot.gameObject.SetActive(false); }
                else
                {
                    float p = Mathf.Clamp01(t);
                    _phraseAlpha.alpha = Keyframes(p, .82f, .14f, 1f, .42f, .64f, 0f, 0f, 0f, .58f, 1f);
                    float sweep = Mathf.Lerp(-11f, 11f, Bezier(p, .14f, .58f, .37f, 1f));
                    _phraseLeft.rectTransform.localRotation = Quaternion.Euler(0, 0, -sweep);
                    _phraseRight.rectTransform.localRotation = Quaternion.Euler(0, 0, sweep);
                    _phraseMarker.anchoredPosition = _phraseMarkerInitial + Vector2.right * ((_phraseX - 520f) * L0UI.Scale);
                    float starScale = p < .3f ? Mathf.Lerp(.86f, 1.13f, Bezier(p / .3f, .2f, .72f, .35f, 1f)) :
                        Mathf.Lerp(1.13f, 1.24f, Bezier((p - .3f) / .7f, .2f, .72f, .35f, 1f));
                    _phraseStars.rectTransform.localScale = Vector3.one * starScale;
                    _phraseStars.color = new Color(1f, 1f, 1f, 1f - p);
                }
            }
            if (_beatAt >= 0f)
            {
                for (int i = 0; i < _lampHalos.Length; i++)
                {
                    float dt = _time - _lampAt[i];
                    if (_lampDuration[i] <= 0f) continue;
                    var color = _lampHalos[i].color;
                    if (dt >= _lampDuration[i])
                    {
                        color.a = .34f;
                        _lampHalos[i].color = color;
                        _lampDuration[i] = 0f;
                        continue;
                    }
                    color.a = Mathf.Lerp(_lampStart[i], .34f, Bezier(dt / _lampDuration[i], .14f, .47f, .28f, 1f));
                    _lampHalos[i].color = color;
                }
            }
        }

        private void UpdateCurtain()
        {
            if (_curtainAt < 0f) return;
            float t = Mathf.Clamp01((_time - _curtainAt) / _curtainLength);
            float alpha = t < .06f ? Bezier(t / .06f, .25f, .1f, .25f, 1f) : 1f;
            _curtainMagicianAlpha.alpha = alpha;
            _curtainRabbitAlpha.alpha = alpha;
            float magicianX = Keyframes(t, _curtainFrom, .1f, _curtainFrom * .59f,
                .2f, _curtainFrom * .18f, 0f, .25f, .1f, .25f, 1f);
            float magicianY = Keyframes(t, 0f, .1f, -5f, .2f, -3f, 0f, .25f, .1f, .25f, 1f);
            if (t >= .25f) { magicianX = 0f; magicianY = 0f; }
            else if (t > .2f)
            {
                float eased = Bezier((t - .2f) / .05f, .25f, .1f, .25f, 1f);
                magicianX = Mathf.LerpUnclamped(_curtainFrom * .18f, 0f, eased);
                magicianY = Mathf.LerpUnclamped(-3f, 0f, eased);
            }
            float rabbitX;
            float rabbitY;
            if (t < .1f)
            {
                float eased = Bezier(t / .1f, .25f, .1f, .25f, 1f);
                rabbitX = Mathf.LerpUnclamped(144f, 108f, eased);
                rabbitY = Mathf.LerpUnclamped(-54f, -87f, eased);
            }
            else if (t < .25f)
            {
                float eased = Bezier((t - .1f) / .15f, .25f, .1f, .25f, 1f);
                rabbitX = Mathf.LerpUnclamped(108f, 0f, eased);
                rabbitY = Mathf.LerpUnclamped(-87f, 0f, eased);
            }
            else { rabbitX = rabbitY = 0f; }
            _curtainMagicianEnter.anchoredPosition = new Vector2((459f + magicianX) * L0UI.Scale,
                -(387f + magicianY) * L0UI.Scale);
            _curtainRabbitEnter.anchoredPosition = new Vector2((626f + rabbitX) * L0UI.Scale,
                -(387f + rabbitY) * L0UI.Scale);
            float bow = t < .25f || t >= .75f ? 0f : t < .5f
                ? Bezier((t - .25f) / .25f, .4f, 0f, .35f, 1f) : t <= .625f ? 1f
                : 1f - Bezier((t - .625f) / .125f, .23f, .65f, .32f, 1f);
            _curtainMagicianBow.anchoredPosition = new Vector2((459f + bow) * L0UI.Scale, -(332f + 16f * bow) * L0UI.Scale);
            _curtainMagicianBow.localRotation = Quaternion.Euler(0, 0, -9f * bow);
            _curtainMagicianBow.localScale = new Vector3(1f + .06f * bow, 1f - .38f * bow, 1f);
            _curtainRabbitBow.anchoredPosition = new Vector2(626f * L0UI.Scale, -(379f + 3f * bow) * L0UI.Scale);
            _curtainRabbitBow.localRotation = Quaternion.Euler(0, 0, -8f * bow);
            _curtainRabbitBow.localScale = new Vector3(1f + .1f * bow, 1f - .36f * bow, 1f);
            bool eyesClosed = t >= .45f && t < .72f;
            _curtainMagicianEyes.gameObject.SetActive(!eyesClosed);
            _curtainMagicianBowEyes.gameObject.SetActive(eyesClosed);
            _curtainRabbitEyes.gameObject.SetActive(!eyesClosed);
            float light = t < .2f ? Mathf.Lerp(0f, .76f, Bezier(t / .2f, 0f, 0f, .58f, 1f)) :
                t < .43f ? .76f : t < .5f ? Mathf.Lerp(.76f, 1f, Bezier((t - .43f) / .07f, 0f, 0f, .58f, 1f)) :
                t < .625f ? 1f : t < .8f ? Mathf.Lerp(1f, .86f, Bezier((t - .625f) / .175f, 0f, 0f, .58f, 1f)) : .86f;
            _curtainLight.color = new Color(1f, 1f, 1f, light);
        }

        private void UpdatePatrons()
        {
            foreach (var p in _patrons)
            {
                float start = _audienceExit[p.group];
                bool leaving = start >= 0f;
                float elapsed = _time - start - p.index * .068f;
                bool gone = leaving && _time - start >= 1.23f;
                p.root.gameObject.SetActive(!gone);
                p.opacity.alpha = p.opacityFade.Value(_time);
                if (gone) continue;
                float progress = leaving ? Mathf.Clamp01(elapsed / .99f) : 0f;
                float walk = Bezier(Mathf.Clamp01((progress - .25f) / .75f), .36f, .02f, .52f, .99f);
                float lift = Bezier(Mathf.Clamp01(progress / .25f), .36f, .02f, .52f, .99f) * 9f;
                float distance = p.facing < 0 ? -(p.x + 57f) : 1157f - p.x;
                float standing = leaving ? Mathf.Clamp01(elapsed / .277f) : 0f;
                float rise = standing < .19f ? Mathf.Lerp(0f, 8f, Bezier(standing / .19f, 0f, 0f, .58f, 1f)) :
                    Mathf.Lerp(8f, -39f, Bezier((standing - .19f) / .81f, 0f, 0f, .58f, 1f));
                float turn = 0f;
                float steps = elapsed - .212f;
                if (leaving && steps >= 0f && steps < .98f)
                {
                    float cycle = Mathf.Repeat(steps / .245f, 2f);
                    float phase = cycle <= 1f ? cycle : 2f - cycle;
                    float segment = phase < .49f ? phase / .49f : (phase - .49f) / .51f;
                    float eased = Bezier(segment, .42f, 0f, .58f, 1f);
                    turn = (phase < .49f ? Mathf.Lerp(8f, -10f, eased) : Mathf.Lerp(-10f, 8f, eased)) * p.facing;
                    rise = phase < .49f ? Mathf.Lerp(0f, -47f, eased) : Mathf.Lerp(-47f, 0f, eased);
                }
                p.exit.anchoredPosition = new Vector2((p.x + distance * walk) * L0UI.Scale,
                    -(p.y - lift) * L0UI.Scale);
                p.stride.anchoredPosition = new Vector2(p.x * L0UI.Scale, -(p.y + rise) * L0UI.Scale);
                p.stride.localRotation = Quaternion.Euler(0, 0, -turn);
                p.feet.gameObject.SetActive(leaving && elapsed >= 0f);
                if (leaving && elapsed >= 0f)
                    p.feet.color = new Color(1f, 1f, 1f, Bezier(Mathf.Clamp01(elapsed / .2f), .25f, .1f, .25f, 1f));
                bool scuffing = leaving && elapsed >= .182f && elapsed < .917f;
                p.scuff.gameObject.SetActive(scuffing);
                if (scuffing)
                {
                    float phase = Mathf.Repeat((elapsed - .182f) / .245f, 1f);
                    float scuffAlpha = phase <= .22f ? Mathf.Lerp(0f, .84f, Bezier(phase / .22f, 0f, 0f, .58f, 1f)) :
                        Mathf.Lerp(.84f, 0f, Bezier((phase - .22f) / .78f, 0f, 0f, .58f, 1f));
                    p.scuff.color = new Color(1f, 1f, 1f, scuffAlpha);
                    p.scuff.rectTransform.anchoredPosition = p.scuffInitial +
                        new Vector2(-9f * p.facing, -4f) * (Bezier(phase, 0f, 0f, .58f, 1f) * L0UI.Scale);
                }
                bool pleased = !leaving && (_reaction == "approve" || _reaction == "cheer" || _reaction == "finale");
                bool boo = leaving || _reaction == "boo";
                p.idleEyes.gameObject.SetActive(!pleased && !boo);
                p.pleasedEyes.gameObject.SetActive(pleased);
                p.booEyes.gameObject.SetActive(boo);
                p.smile.gameObject.SetActive(!pleased && !boo);
                p.pleasedMouth.gameObject.SetActive(pleased);
                p.booMouth.gameObject.SetActive(boo);
                float reactionTime = _time - _reactionAt;
                float bodyY = 0f, bodyAngle = 0f, bodyXScale = 1f, bodyYScale = 1f;
                float pawY = 0f, pawAngle = 0f;
                bool accent = _phraseAt >= 0f && _phraseLength < 1f && !leaving;
                if (leaving)
                {
                    bodyAngle = 9f * p.facing;
                    bodyYScale = .95f;
                    pawY = 5f;
                    pawAngle = -.32f;
                }
                else if (accent)
                {
                    float bodyElapsed = _time - _phraseAt;
                    if (bodyElapsed < .86f)
                    {
                        float t = Mathf.Repeat(bodyElapsed / .43f, 1f);
                        bodyY = Keyframes(t, -11f, .43f, -15f - 3f * (p.id % 3 + 1), .78f, 2f, 0f, 0f, 0f, .58f, 1f);
                        bodyAngle = Keyframes(t, -2f, .43f, 3f, .78f, 0f, 0f, 0f, 0f, .58f, 1f);
                        bodyYScale = Keyframes(t, 1f, .43f, 1f, .78f, .985f, 1f, 0f, 0f, .58f, 1f);
                    }
                    if (bodyElapsed < .76f)
                    {
                        float t = Mathf.Repeat(bodyElapsed / .38f, 1f);
                        if (t <= .24f) { pawY = -25f; pawAngle = 1f; }
                        else if (t <= .48f)
                        {
                            float k = Bezier((t - .24f) / .24f, 0f, 0f, .58f, 1f);
                            pawY = Mathf.Lerp(-25f, -18f, k);
                            pawAngle = Mathf.Lerp(1f, -.28f, k);
                        }
                        else if (t <= .76f)
                        {
                            float k = Bezier((t - .48f) / .28f, 0f, 0f, .58f, 1f);
                            pawY = Mathf.Lerp(-18f, -24f, k);
                            pawAngle = Mathf.Lerp(-.28f, 1f, k);
                        }
                        else
                        {
                            float k = Bezier((t - .76f) / .24f, 0f, 0f, .58f, 1f);
                            pawY = Mathf.Lerp(-24f, 0f, k);
                            pawAngle = 1f - k;
                        }
                    }
                }
                else if (_reaction == "approve")
                {
                    float t = Mathf.Clamp01((reactionTime + p.id * .001f) / .34f);
                    float liftAmount = _act == 3 ? 16f : _act == 2 ? 12f : 9f;
                    bodyY = Keyframes(t, -3f, .3f, -liftAmount, .72f, 1f, 0f, .24f, .62f, .34f, 1f);
                    bodyXScale = Keyframes(t, 1f, .3f, 1.045f, .72f, 1f, 1f, .24f, .62f, .34f, 1f);
                    bodyYScale = Keyframes(t, 1.015f, .3f, 1.025f, .72f, .96f, 1f, .24f, .62f, .34f, 1f);
                    float pawTime = Mathf.Clamp01(reactionTime / .32f);
                    if (pawTime <= .33f) { pawY = -18f; pawAngle = 1f; }
                    else if (pawTime <= .61f)
                    {
                        float k = Bezier((pawTime - .33f) / .28f, 0f, 0f, .58f, 1f);
                        pawY = Mathf.Lerp(-18f, -11f, k);
                        pawAngle = Mathf.Lerp(1f, .55f, k);
                    }
                    else
                    {
                        float k = Bezier((pawTime - .61f) / .39f, 0f, 0f, .58f, 1f);
                        pawY = Mathf.Lerp(-11f, 0f, k);
                        pawAngle = Mathf.Lerp(.55f, 0f, k);
                    }
                }
                else if (_reaction == "cheer" || _reaction == "finale")
                {
                    float bodyTime = reactionTime + p.id * .027f;
                    float bodyTotal = .49f * (_reaction == "finale" ? 5f : 2f);
                    if (bodyTime < bodyTotal)
                    {
                        float t = Mathf.Repeat(bodyTime / .49f, 1f);
                        bodyY = Keyframes(t, 0f, .37f, -13f - 3f * (p.id % 3 + 1), .73f, 2f, 0f, .42f, 0f, .58f, 1f);
                        bodyAngle = Keyframes(t, 0f, .37f, -6f, .73f, 4f, 0f, .42f, 0f, .58f, 1f);
                        bodyYScale = Keyframes(t, 1f, .37f, 1f, .73f, .95f, 1f, .42f, 0f, .58f, 1f);
                    }
                    float pawTime = reactionTime + p.id * .022f;
                    if (pawTime < .46f * (_reaction == "finale" ? 6f : 3f))
                    {
                        float t = Mathf.Repeat(pawTime / .46f, 1f);
                        pawY = Keyframes(t, 0f, .29f, -26f, .58f, -21f, 0f, .42f, 0f, .58f, 1f);
                        pawAngle = Keyframes(t, 0f, .29f, 1f, .58f, -.45f, 0f, .42f, 0f, .58f, 1f);
                    }
                }
                else if (_reaction == "boo")
                {
                    float t = Mathf.Clamp01((reactionTime + p.id * .008f) / .905f);
                    if (t <= .23f)
                    {
                        float k = Bezier(t / .23f, .42f, 0f, .58f, 1f);
                        bodyY = Mathf.Lerp(1f, 15f, k); bodyAngle = Mathf.Lerp(0f, -9f, k);
                        bodyXScale = Mathf.Lerp(1f, 1.035f, k); bodyYScale = Mathf.Lerp(.98f, .86f, k);
                    }
                    else if (t <= .65f) { bodyY = 15f; bodyAngle = -9f; bodyXScale = 1.035f; bodyYScale = .86f; }
                    else if (t <= .77f)
                    {
                        float k = Bezier((t - .65f) / .12f, .42f, 0f, .58f, 1f);
                        bodyY = Mathf.Lerp(15f, 10f, k); bodyAngle = Mathf.Lerp(-9f, -4f, k);
                        bodyXScale = Mathf.Lerp(1.035f, 1f, k); bodyYScale = Mathf.Lerp(.86f, .93f, k);
                    }
                    else
                    {
                        float k = Bezier((t - .77f) / .23f, .42f, 0f, .58f, 1f);
                        bodyY = Mathf.Lerp(10f, 0f, k); bodyAngle = Mathf.Lerp(-4f, 0f, k);
                        bodyYScale = Mathf.Lerp(.93f, 1f, k);
                    }
                }
                p.body.anchoredPosition = new Vector2(p.x, -(p.y + bodyY)) * L0UI.Scale;
                p.body.localRotation = Quaternion.Euler(0, 0, -bodyAngle);
                p.body.localScale = new Vector3(bodyXScale, bodyYScale, 1f);
                p.leftPaw.anchoredPosition = p.leftPawInitial + Vector2.down * (pawY * L0UI.Scale);
                p.rightPaw.anchoredPosition = p.rightPawInitial + Vector2.down * (pawY * L0UI.Scale);
                p.leftPaw.localRotation = Quaternion.Euler(0, 0, -40f * pawAngle);
                p.rightPaw.localRotation = Quaternion.Euler(0, 0, 40f * pawAngle);
                bool applause = !leaving && _reaction == "approve" && p.index % 2 == 1 && reactionTime < .325f;
                p.applause.gameObject.SetActive(applause);
                if (applause)
                {
                    float t = reactionTime / .325f;
                    float alpha = t <= .25f ? .9f : Mathf.Lerp(.9f, 0f, Bezier((t - .25f) / .75f, 0f, 0f, .58f, 1f));
                    p.applause.color = new Color(1f, 1f, 1f, alpha);
                }
                float dismayTime = leaving ? _time - start : reactionTime;
                bool dismay = boo && p.index % 2 == 0 && dismayTime < .55f;
                p.dismay.gameObject.SetActive(dismay);
                if (dismay)
                {
                    float t = Mathf.Clamp01(dismayTime / .55f);
                    float alpha = t <= .33f ? .78f : Mathf.Lerp(.78f, 0f, Bezier((t - .33f) / .67f, 0f, 0f, .58f, 1f));
                    p.dismay.color = new Color(1f, 1f, 1f, alpha);
                }
            }
        }

        internal static float Bezier(float progress, float x1, float y1, float x2, float y2)
        {
            if (progress <= 0f) return 0f;
            if (progress >= 1f) return 1f;
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 16; i++)
            {
                float t = (lo + hi) * .5f;
                float x = 3f * (1f - t) * (1f - t) * t * x1 + 3f * (1f - t) * t * t * x2 + t * t * t;
                if (x < progress) lo = t; else hi = t;
            }
            float u = (lo + hi) * .5f;
            return 3f * (1f - u) * (1f - u) * u * y1 + 3f * (1f - u) * u * u * y2 + u * u * u;
        }

        private static float Keyframes(float t, float start, float at1, float value1, float at2, float value2,
            float end, float x1, float y1, float x2, float y2)
        {
            if (t <= at1) return Mathf.LerpUnclamped(start, value1, Bezier(t / at1, x1, y1, x2, y2));
            if (t <= at2) return Mathf.LerpUnclamped(value1, value2, Bezier((t - at1) / (at2 - at1), x1, y1, x2, y2));
            return Mathf.LerpUnclamped(value2, end, Bezier((t - at2) / (1f - at2), x1, y1, x2, y2));
        }

        public void Stop()
        {
            _running = false;
            _move = false;
            _boxContactPending = false;
        }
    }
}
