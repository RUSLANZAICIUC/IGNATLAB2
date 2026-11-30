using System.Collections;
using System.Collections.Generic;
using TicTacToe.Audio;
using TicTacToe.Core;
using TicTacToe.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TicTacToe.Game
{
    /// <summary>
    /// Subtle tactile hover and press scale feedback for minimalist UI buttons.
    /// </summary>
    internal sealed class MinimalButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private float _targetScale = 1f;
        private float _currentScale = 1f;
        private bool _hovered;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _targetScale = 1.035f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _targetScale = 1f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _targetScale = 0.965f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = _hovered ? 1.035f : 1f;
        }

        private void Update()
        {
            if (!Mathf.Approximately(_currentScale, _targetScale))
            {
                _currentScale = Mathf.Lerp(_currentScale, _targetScale, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
                transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }
    }

    /// <summary>
    /// Main game controller and procedural minimalist UI builder for Tic-Tac-Toe 3x3 (Human vs Minimax AI).
    /// </summary>
    public sealed class TicTacToeApp : MonoBehaviour
    {
        private const float BoardCardSize = 392f;
        private const float CellSize = 112f;
        private const float CellSpacing = 12f;
        private const float BoardAnchorY = -364f;
        private const float AiThinkDelaySeconds = 0.36f;
        private const int FontOversample = 3;

        private ProceduralAssets _assets;
        private ProceduralAudio _audio;
        private ThemePalette _palette = ThemePalette.Dark;
        private bool _isDarkTheme = true;

        private Font _uiFontRegular;
        private Font _uiFontSemibold;
        private Canvas _canvas;
        private Camera _mainCamera;

        // UI References for theming & updates
        private Image _bgImage;
        private Image _bgGlowImage;
        private AmbientParticles _particles;

        private Image _analysisBtnBg;
        private Image _analysisBtnIcon;
        private Image _soundBtnBg;
        private Image _soundBtnIcon;
        private Image _themeBtnBg;
        private Image _themeBtnIcon;

        private Image _scoreCardBg;
        private Image _scoreCardBorder;
        private Text _humanScoreLabel;
        private Text _humanScoreValue;
        private Text _drawScoreLabel;
        private Text _drawScoreValue;
        private Text _aiScoreLabel;
        private Text _aiScoreValue;

        private Image _statusDot;
        private Text _statusText;
        private Text _analysisInfoText;

        private RectTransform _boardContainer;
        private Image _boardShadow;
        private Image _boardBg;
        private Image _boardBorder;
        private RectTransform _winLineRt;
        private Image _winLineImg;
        private readonly BoardCellView[] _cellViews = new BoardCellView[GameState.CellCount];

        private Image _sidePillBg;
        private Image _sideXBtnBg;
        private Text _sideXBtnText;
        private Image _sideOBtnBg;
        private Text _sideOBtnText;

        private Image _resetBtnBg;
        private Image _resetBtnIcon;
        private Text _resetBtnText;

        // Game State
        private GameState _state;
        private BoardMark _humanMark = BoardMark.X;
        private BoardMark _aiMark = BoardMark.O;
        private bool _isHumanTurn;
        private bool _isGameOver;
        private bool _showAnalysis;
        private int _roundGeneration;

        private int _humanWins;
        private int _draws;
        private int _aiWins;

        private readonly System.Random _rng = new System.Random();
        private Coroutine _aiCoroutine;
        private Coroutine _winLineCoroutine;
        private Coroutine _shakeCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (FindFirstObjectByType<TicTacToeApp>() != null)
            {
                return;
            }

            var go = new GameObject("TicTacToeApp");
            go.AddComponent<TicTacToeApp>();
        }

        private void Awake()
        {
            InitializeFonts();
            EnsureEventSystem();

            _assets = new ProceduralAssets();
            _audio = new ProceduralAudio(gameObject);

            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _mainCamera.clearFlags = CameraClearFlags.SolidColor;
                _mainCamera.backgroundColor = _palette.Background;
            }

            BuildUI();
            ApplyTheme(_palette);
            StartNewRound(playSound: false);
        }

        private void OnDestroy()
        {
            _assets?.Dispose();
            _audio?.Dispose();
        }

        private void Update()
        {
            // Pulsing indicator dot while AI is thinking
            if (_statusDot != null && !_isGameOver && !_isHumanTurn)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f);
                Color c = _aiMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
                c.a = pulse;
                _statusDot.color = c;
            }

            // Keyboard shortcuts via New Input System
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame)
            {
                OnResetClicked();
            }
            else if (kb.mKey.wasPressedThisFrame)
            {
                OnToggleMute();
            }
            else if (kb.tKey.wasPressedThisFrame)
            {
                OnToggleTheme();
            }
            else if (kb.aKey.wasPressedThisFrame)
            {
                OnToggleAnalysis();
            }
        }

        private void InitializeFonts()
        {
            _uiFontRegular = LoadBestFont(new[] { "Segoe UI", "Inter", "Roboto", "Helvetica Neue", "Arial" }, 48);
            _uiFontSemibold = LoadBestFont(new[] { "Segoe UI Semibold", "Segoe UI", "Inter", "Roboto", "Arial" }, 48);
        }

        private static Font LoadBestFont(string[] names, int defaultSize)
        {
            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(names, defaultSize);
            }
            catch
            {
                font = null;
            }

            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return font;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }

                return;
            }

            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(esGo);
        }

        #region UI Construction

        private void BuildUI()
        {
            var canvasGo = new GameObject("MinimalCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 780f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.65f;

            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();

            // Background layer
            _bgImage = CreatePanel("Background", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null);
            _bgImage.raycastTarget = false;

            _bgGlowImage = CreatePanel("BackgroundGlow", canvasRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 960f), _assets.CircleGlow);
            _bgGlowImage.raycastTarget = false;

            // Ambient particles layer
            var particleGo = new GameObject("AmbientParticles", typeof(RectTransform));
            var particleRt = particleGo.GetComponent<RectTransform>();
            particleRt.SetParent(canvasRt, false);
            particleRt.anchorMin = Vector2.zero;
            particleRt.anchorMax = Vector2.one;
            particleRt.offsetMin = Vector2.zero;
            particleRt.offsetMax = Vector2.zero;
            _particles = particleGo.AddComponent<AmbientParticles>();
            _particles.Initialize(_assets);

            // Main centered column
            var columnGo = new GameObject("MainColumn", typeof(RectTransform));
            var columnRt = columnGo.GetComponent<RectTransform>();
            columnRt.SetParent(canvasRt, false);
            columnRt.anchorMin = new Vector2(0.5f, 0.5f);
            columnRt.anchorMax = new Vector2(0.5f, 0.5f);
            columnRt.pivot = new Vector2(0.5f, 0.5f);
            columnRt.sizeDelta = new Vector2(440f, 686f);

            BuildTopBar(columnRt);
            BuildScoreboard(columnRt);
            BuildStatusArea(columnRt);
            BuildBoard(columnRt);
            BuildBottomControls(columnRt);
        }

        private void BuildTopBar(RectTransform parent)
        {
            var topBar = CreateRect("TopBar", parent, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(BoardCardSize, 40f));

            // Clean centered utility buttons without header titles
            (_analysisBtnBg, _analysisBtnIcon) = CreateIconButton("BtnAnalysis", topBar, new Vector2(0.5f, 0.5f), new Vector2(-48f, 0f), _assets.IconBrain, OnToggleAnalysis);
            (_soundBtnBg, _soundBtnIcon) = CreateIconButton("BtnSound", topBar, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), _assets.IconSoundOn, OnToggleMute);
            (_themeBtnBg, _themeBtnIcon) = CreateIconButton("BtnTheme", topBar, new Vector2(0.5f, 0.5f), new Vector2(48f, 0f), _assets.IconTheme, OnToggleTheme);
        }

        private void BuildScoreboard(RectTransform parent)
        {
            var scoreRt = CreateRect("Scoreboard", parent, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(BoardCardSize, 66f));

            _scoreCardBg = scoreRt.gameObject.AddComponent<Image>();
            _scoreCardBg.sprite = _assets.RoundedRect;
            _scoreCardBg.type = Image.Type.Sliced;

            _scoreCardBorder = CreatePanel("Border", scoreRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, _assets.RoundedOutline);
            _scoreCardBorder.type = Image.Type.Sliced;
            _scoreCardBorder.raycastTarget = false;

            (_humanScoreLabel, _humanScoreValue) = CreateScoreColumn(scoreRt, -124f, "ВЫ (X)");
            (_drawScoreLabel, _drawScoreValue) = CreateScoreColumn(scoreRt, 0f, "НИЧЬИ");
            (_aiScoreLabel, _aiScoreValue) = CreateScoreColumn(scoreRt, 124f, "ИИ (O)");
        }

        private (Text label, Text value) CreateScoreColumn(RectTransform parent, float xOffset, string title)
        {
            var col = CreateRect($"Col_{title}", parent, new Vector2(0.5f, 0.5f), new Vector2(xOffset, 0f), new Vector2(114f, 54f));

            var lbl = CreateCrispText("Label", col, title, 12, FontStyle.Normal, TextAnchor.MiddleCenter, semibold: true);
            lbl.rectTransform.anchorMin = new Vector2(-1f, 0.14f);
            lbl.rectTransform.anchorMax = new Vector2(2f, 1.40f);

            var val = CreateCrispText("Value", col, "0", 24, FontStyle.Bold, TextAnchor.MiddleCenter, semibold: true);
            val.rectTransform.anchorMin = new Vector2(-1f, -0.42f);
            val.rectTransform.anchorMax = new Vector2(2f, 0.96f);

            return (lbl, val);
        }

        private void BuildStatusArea(RectTransform parent)
        {
            var statusRt = CreateRect("StatusArea", parent, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(BoardCardSize, 42f));

            var rowRt = CreateRect("StatusRow", statusRt, new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(BoardCardSize, 24f));
            var dotGo = new GameObject("StatusDot", typeof(RectTransform), typeof(Image));
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.SetParent(rowRt, false);
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.anchoredPosition = new Vector2(-56f, 0f);
            dotRt.sizeDelta = new Vector2(8f, 8f);
            _statusDot = dotGo.GetComponent<Image>();
            _statusDot.sprite = _assets.CircleSolid;
            _statusDot.raycastTarget = false;

            _statusText = CreateCrispText("StatusText", rowRt, "Ваш ход", 17, FontStyle.Normal, TextAnchor.MiddleCenter, semibold: true);

            var infoRt = CreateRect("AnalysisRow", statusRt, new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(BoardCardSize, 18f));
            _analysisInfoText = CreateCrispText("AnalysisInfo", infoRt, "", 12, FontStyle.Normal, TextAnchor.MiddleCenter, semibold: false);
        }

        private void BuildBoard(RectTransform parent)
        {
            _boardContainer = CreateRect("BoardCard", parent, new Vector2(0.5f, 1f), new Vector2(0f, BoardAnchorY), new Vector2(BoardCardSize, BoardCardSize));

            // Soft drop shadow behind board card
            _boardShadow = CreatePanel("Shadow", _boardContainer, Vector2.zero, Vector2.one, new Vector2(-18f, -24f), new Vector2(18f, 12f), _assets.SoftShadow);
            _boardShadow.type = Image.Type.Sliced;
            _boardShadow.raycastTarget = false;

            _boardBg = CreatePanel("Surface", _boardContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, _assets.RoundedRect);
            _boardBg.type = Image.Type.Sliced;
            _boardBg.raycastTarget = false;

            _boardBorder = CreatePanel("Border", _boardContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, _assets.RoundedOutline);
            _boardBorder.type = Image.Type.Sliced;
            _boardBorder.raycastTarget = false;

            // 3x3 cells
            float step = CellSize + CellSpacing;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int index = row * 3 + col;
                    float x = (col - 1) * step;
                    float y = (1 - row) * step;

                    var cellGo = new GameObject($"Cell_{index}", typeof(RectTransform));
                    var cellRt = cellGo.GetComponent<RectTransform>();
                    cellRt.SetParent(_boardContainer, false);
                    cellRt.anchorMin = new Vector2(0.5f, 0.5f);
                    cellRt.anchorMax = new Vector2(0.5f, 0.5f);
                    cellRt.anchoredPosition = new Vector2(x, y);
                    cellRt.sizeDelta = new Vector2(CellSize, CellSize);

                    var cellView = cellGo.AddComponent<BoardCellView>();
                    cellView.Initialize(index, _assets, _uiFontSemibold, CellSize, OnCellClicked, OnCellHovered);
                    _cellViews[index] = cellView;
                }
            }

            // Winning strike-through line overlay
            var winGo = new GameObject("WinStrikeLine", typeof(RectTransform), typeof(Image));
            _winLineRt = winGo.GetComponent<RectTransform>();
            _winLineRt.SetParent(_boardContainer, false);
            _winLineRt.anchorMin = new Vector2(0.5f, 0.5f);
            _winLineRt.anchorMax = new Vector2(0.5f, 0.5f);
            _winLineRt.pivot = new Vector2(0f, 0.5f);
            _winLineRt.sizeDelta = new Vector2(9f, 9f);

            _winLineImg = winGo.GetComponent<Image>();
            _winLineImg.sprite = _assets.CapsuleLine;
            _winLineImg.type = Image.Type.Sliced;
            _winLineImg.raycastTarget = false;
            winGo.SetActive(false);
        }

        private void BuildBottomControls(RectTransform parent)
        {
            // Segmented side choice pill
            var sideRt = CreateRect("SideSelector", parent, new Vector2(0.5f, 1f), new Vector2(0f, -598f), new Vector2(BoardCardSize, 42f));
            _sidePillBg = sideRt.gameObject.AddComponent<Image>();
            _sidePillBg.sprite = _assets.RoundedRect;
            _sidePillBg.type = Image.Type.Sliced;

            (_sideXBtnBg, _sideXBtnText) = CreateSegmentButton(sideRt, "BtnSideX", "Играть за X (1-й)", -BoardCardSize * 0.245f, BoardCardSize * 0.48f, () => SelectHumanMark(BoardMark.X));
            (_sideOBtnBg, _sideOBtnText) = CreateSegmentButton(sideRt, "BtnSideO", "Играть за O (2-й)", BoardCardSize * 0.245f, BoardCardSize * 0.48f, () => SelectHumanMark(BoardMark.O));

            // Primary Reset / New Game Button
            var resetRt = CreateRect("BtnNewGame", parent, new Vector2(0.5f, 1f), new Vector2(0f, -656f), new Vector2(BoardCardSize, 48f));
            _resetBtnBg = resetRt.gameObject.AddComponent<Image>();
            _resetBtnBg.sprite = _assets.RoundedRect;
            _resetBtnBg.type = Image.Type.Sliced;

            var btn = resetRt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnResetClicked);
            resetRt.gameObject.AddComponent<MinimalButtonFeedback>();

            _resetBtnText = CreateCrispText("Label", resetRt, "Новая партия", 15, FontStyle.Normal, TextAnchor.MiddleCenter, semibold: true);
            _resetBtnText.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            _resetBtnText.raycastTarget = false;

            float labelWidth = _resetBtnText.preferredWidth / FontOversample;
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.SetParent(resetRt, false);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(-labelWidth * 0.5f - 6f, 0f);
            iconRt.sizeDelta = new Vector2(18f, 18f);
            _resetBtnIcon = iconGo.GetComponent<Image>();
            _resetBtnIcon.sprite = _assets.IconReset;
            _resetBtnIcon.raycastTarget = false;
        }

        private (Image bg, Image icon) CreateIconButton(
            string name,
            RectTransform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Sprite iconSprite,
            UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreateRect(name, parent, anchor, anchoredPos, new Vector2(36f, 36f));

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _assets.RoundedRect;
            bg.type = Image.Type.Sliced;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<MinimalButtonFeedback>();

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.SetParent(rt, false);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(19f, 19f);

            var icon = iconGo.GetComponent<Image>();
            icon.sprite = iconSprite;
            icon.raycastTarget = false;

            return (bg, icon);
        }

        private (Image bg, Text label) CreateSegmentButton(
            RectTransform parent,
            string name,
            string text,
            float xOffset,
            float width,
            UnityEngine.Events.UnityAction onClick)
        {
            var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(xOffset, 0f), new Vector2(width, 34f));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _assets.RoundedRect;
            bg.type = Image.Type.Sliced;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<MinimalButtonFeedback>();

            var lbl = CreateCrispText("Label", rt, text, 13, FontStyle.Normal, TextAnchor.MiddleCenter, semibold: true);
            lbl.raycastTarget = false;

            return (bg, lbl);
        }

        private static RectTransform CreateRect(string name, RectTransform parent, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image CreatePanel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        /// <summary>
        /// Creates a 3x oversampled UI.Text so glyphs are rasterized crisply even on compact viewports.
        /// </summary>
        private Text CreateCrispText(
            string name,
            RectTransform parent,
            string content,
            int logicalFontSize,
            FontStyle style,
            TextAnchor align,
            bool semibold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(-1f, -1f);
            rt.anchorMax = new Vector2(2f, 2f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            float invScale = 1f / FontOversample;
            rt.localScale = new Vector3(invScale, invScale, 1f);

            var txt = go.GetComponent<Text>();
            txt.font = semibold ? _uiFontSemibold : _uiFontRegular;
            txt.text = content;
            txt.fontSize = logicalFontSize * FontOversample;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        #endregion

        #region Game Loop & State Management

        private void StartNewRound(bool playSound)
        {
            _roundGeneration++;

            if (_aiCoroutine != null)
            {
                StopCoroutine(_aiCoroutine);
                _aiCoroutine = null;
            }

            if (_winLineCoroutine != null)
            {
                StopCoroutine(_winLineCoroutine);
                _winLineCoroutine = null;
            }

            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = null;
                _boardContainer.anchoredPosition = new Vector2(0f, BoardAnchorY);
            }

            _winLineRt.gameObject.SetActive(false);

            CellPlayer startingPlayer = _humanMark == BoardMark.X ? CellPlayer.Human : CellPlayer.AI;
            _state = new GameState(startingPlayer);
            _isGameOver = false;
            _isHumanTurn = startingPlayer == CellPlayer.Human;

            for (int i = 0; i < _cellViews.Length; i++)
            {
                _cellViews[i].ClearImmediate();
                _cellViews[i].SetInteractable(_isHumanTurn, _humanMark);
            }

            UpdateScoreLabels();
            UpdateSideSelectorVisuals();

            if (playSound)
            {
                _audio.PlayReset();
            }

            if (_isHumanTurn)
            {
                SetStatus("Ваш ход", _humanMark == BoardMark.X ? _palette.MarkX : _palette.MarkO, showDot: true);
                RefreshAnalysisOverlay(null, 0, null);
            }
            else
            {
                SetStatus("ИИ анализирует…", _aiMark == BoardMark.X ? _palette.MarkX : _palette.MarkO, showDot: true);
                ClearScoreHints();
                _aiCoroutine = StartCoroutine(AiTurnRoutine(_roundGeneration));
            }
        }

        private void SelectHumanMark(BoardMark mark)
        {
            if (_humanMark == mark) return;

            _audio.PlayUiClick();
            _humanMark = mark;
            _aiMark = mark == BoardMark.X ? BoardMark.O : BoardMark.X;
            StartNewRound(playSound: false);
        }

        private void OnCellHovered(int index)
        {
            if (_isHumanTurn && !_isGameOver && _state.IsEmpty(index))
            {
                _audio.PlayHover();
            }
        }

        private void OnCellClicked(int index)
        {
            if (!_isHumanTurn || _isGameOver || !_state.IsEmpty(index))
            {
                return;
            }

            _state = MinimaxAI.ApplyMove(_state, index, CellPlayer.Human);
            _cellViews[index].SetMarkAnimated(CellPlayer.Human, _humanMark);
            _audio.PlayHumanMove();

            _isHumanTurn = false;
            SetBoardInteractable(false);
            ClearScoreHints();

            if (CheckAndHandleGameEnd())
            {
                return;
            }

            SetStatus("ИИ анализирует…", _aiMark == BoardMark.X ? _palette.MarkX : _palette.MarkO, showDot: true);
            _aiCoroutine = StartCoroutine(AiTurnRoutine(_roundGeneration));
        }

        private IEnumerator AiTurnRoutine(int generation)
        {
            yield return new WaitForSecondsRealtime(AiThinkDelaySeconds);

            if (generation != _roundGeneration || _isGameOver)
            {
                yield break;
            }

            int bestMove = MinimaxAI.ChooseBestMove(_state, out List<MoveEvaluation> evals, out int nodesExplored, _rng);
            _state = MinimaxAI.ApplyMove(_state, bestMove, CellPlayer.AI);

            _cellViews[bestMove].SetMarkAnimated(CellPlayer.AI, _aiMark);
            _audio.PlayAiMove();

            if (CheckAndHandleGameEnd(evals, nodesExplored, bestMove))
            {
                _aiCoroutine = null;
                yield break;
            }

            _isHumanTurn = true;
            SetBoardInteractable(true);
            SetStatus("Ваш ход", _humanMark == BoardMark.X ? _palette.MarkX : _palette.MarkO, showDot: true);
            RefreshAnalysisOverlay(evals, nodesExplored, bestMove);
            _aiCoroutine = null;
        }

        private bool CheckAndHandleGameEnd(List<MoveEvaluation> lastAiEvals = null, int nodesExplored = 0, int? lastAiMove = null)
        {
            if (!MinimaxAI.IsTerminal(_state))
            {
                return false;
            }

            _isGameOver = true;
            _isHumanTurn = false;
            SetBoardInteractable(false);
            ClearScoreHints();

            CellPlayer winner = MinimaxAI.CheckWinner(_state, out int[] winLine);

            if (winner == CellPlayer.AI)
            {
                _aiWins++;
                UpdateScoreLabels();
                StartCoroutine(BumpRect((RectTransform)_aiScoreValue.rectTransform.parent));

                Color winColor = _aiMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
                SetStatus("Победа ИИ", winColor, showDot: false);
                ApplyWinVisuals(winLine, winColor);
                _audio.PlayAiWin();
            }
            else if (winner == CellPlayer.Human)
            {
                _humanWins++;
                UpdateScoreLabels();
                StartCoroutine(BumpRect((RectTransform)_humanScoreValue.rectTransform.parent));

                Color winColor = _humanMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
                SetStatus("Вы победили!", winColor, showDot: false);
                ApplyWinVisuals(winLine, winColor);
                _audio.PlayHumanWin();
            }
            else
            {
                _draws++;
                UpdateScoreLabels();
                StartCoroutine(BumpRect((RectTransform)_drawScoreValue.rectTransform.parent));

                SetStatus("Ничья", _palette.DrawAccent, showDot: false);
                for (int i = 0; i < _cellViews.Length; i++)
                {
                    _cellViews[i].SetDrawDim();
                }

                Vector2 boardCenter = _particles.transform.InverseTransformPoint(_boardContainer.position);
                _particles.EmitBurst(boardCenter, _palette.DrawAccent, 14);
                _audio.PlayDraw();
            }

            if (_showAnalysis && lastAiMove.HasValue)
            {
                RefreshAnalysisOverlay(lastAiEvals, nodesExplored, lastAiMove);
            }

            return true;
        }

        private void ApplyWinVisuals(int[] winLine, Color winColor)
        {
            var winSet = new HashSet<int>(winLine);
            for (int i = 0; i < _cellViews.Length; i++)
            {
                _cellViews[i].SetWinHighlight(winSet.Contains(i));
            }

            _winLineCoroutine = StartCoroutine(AnimateWinLine(winLine[0], winLine[2], winColor));
            _shakeCoroutine = StartCoroutine(AnimateBoardShake());

            Vector3 midWorld = (_cellViews[winLine[0]].RectTransform.position +
                                _cellViews[winLine[2]].RectTransform.position) * 0.5f;
            Vector2 midInParticles = _particles.transform.InverseTransformPoint(midWorld);
            _particles.EmitBurst(midInParticles, winColor, 20);
        }

        private IEnumerator AnimateWinLine(int startIdx, int endIdx, Color lineColor)
        {
            // Wait for the final winning mark to finish drawing before sweeping the strike line
            yield return new WaitForSecondsRealtime(0.25f);

            Vector2 startPos = _cellViews[startIdx].RectTransform.anchoredPosition;
            Vector2 endPos = _cellViews[endIdx].RectTransform.anchoredPosition;
            Vector2 delta = endPos - startPos;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            const float overhang = 30f;
            Vector2 dir = delta.normalized;
            Vector2 adjustedStart = startPos - dir * overhang;
            float fullLength = delta.magnitude + overhang * 2f;
            const float thickness = 8.5f;

            _winLineRt.anchoredPosition = adjustedStart;
            _winLineRt.localRotation = Quaternion.Euler(0f, 0f, angle);
            _winLineRt.sizeDelta = new Vector2(thickness, thickness);
            _winLineImg.color = lineColor;
            _winLineRt.gameObject.SetActive(true);

            const float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - p, 4f);
                _winLineRt.sizeDelta = new Vector2(Mathf.Lerp(thickness, fullLength, eased), thickness);
                yield return null;
            }

            _winLineRt.sizeDelta = new Vector2(fullLength, thickness);
            _winLineCoroutine = null;
        }

        private IEnumerator AnimateBoardShake()
        {
            Vector2 origin = new Vector2(0f, BoardAnchorY);
            const float duration = 0.26f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float amp = (1f - p) * 4.5f;
                float offsetX = Mathf.Sin(elapsed * 55f) * amp;
                float offsetY = Mathf.Cos(elapsed * 47f) * amp * 0.5f;
                _boardContainer.anchoredPosition = origin + new Vector2(offsetX, offsetY);
                yield return null;
            }

            _boardContainer.anchoredPosition = origin;
            _shakeCoroutine = null;
        }

        private static IEnumerator BumpRect(RectTransform rt)
        {
            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float s = 1f + Mathf.Sin(p * Mathf.PI) * 0.16f;
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            rt.localScale = Vector3.one;
        }

        #endregion

        #region Controls, Theme & Analysis Overlay

        private void OnResetClicked()
        {
            StartNewRound(playSound: true);
        }

        private void OnToggleMute()
        {
            _audio.IsMuted = !_audio.IsMuted;
            _soundBtnIcon.sprite = _audio.IsMuted ? _assets.IconSoundOff : _assets.IconSoundOn;
            _soundBtnIcon.color = _audio.IsMuted ? _palette.TextMuted : _palette.TextPrimary;
            if (!_audio.IsMuted)
            {
                _audio.PlayUiClick();
            }
        }

        private void OnToggleTheme()
        {
            _audio.PlayUiClick();
            _isDarkTheme = !_isDarkTheme;
            ApplyTheme(_isDarkTheme ? ThemePalette.Dark : ThemePalette.Light);
        }

        private void OnToggleAnalysis()
        {
            _audio.PlayUiClick();
            _showAnalysis = !_showAnalysis;
            _analysisBtnBg.color = _showAnalysis ? _palette.PillActive : _palette.PillSurface;
            _analysisBtnIcon.color = _showAnalysis ? _palette.MarkO : _palette.TextSecondary;

            if (!_showAnalysis)
            {
                ClearScoreHints();
                _analysisInfoText.text = "";
            }
            else if (_isHumanTurn && !_isGameOver)
            {
                RefreshAnalysisOverlay(null, 0, null);
            }
        }

        private void RefreshAnalysisOverlay(List<MoveEvaluation> aiEvals, int nodesExplored, int? chosenMove)
        {
            if (!_showAnalysis)
            {
                _analysisInfoText.text = "";
                return;
            }

            if (_isGameOver)
            {
                if (chosenMove.HasValue)
                {
                    _analysisInfoText.text = $"ИИ: клетка #{chosenMove.Value + 1} · узлов: {nodesExplored:N0}";
                }

                return;
            }

            if (_isHumanTurn)
            {
                List<int> valid = MinimaxAI.GetValidMoves(_state);
                int bestHumanScore = int.MaxValue;
                var humanEvals = new Dictionary<int, int>(valid.Count);

                for (int i = 0; i < valid.Count; i++)
                {
                    int mv = valid[i];
                    GameState next = MinimaxAI.ApplyMove(_state, mv, CellPlayer.Human);
                    int score = MinimaxAI.Minimax(next, 1, isMaximizing: true);
                    humanEvals[mv] = score;
                    if (score < bestHumanScore)
                    {
                        bestHumanScore = score;
                    }
                }

                for (int i = 0; i < _cellViews.Length; i++)
                {
                    if (humanEvals.TryGetValue(i, out int s))
                    {
                        _cellViews[i].SetScoreHint(true, s, s == bestHumanScore);
                    }
                    else
                    {
                        _cellViews[i].SetScoreHint(false, null, false);
                    }
                }

                if (chosenMove.HasValue)
                {
                    _analysisInfoText.text = $"Ход ИИ: клетка #{chosenMove.Value + 1} · узлов: {nodesExplored:N0}";
                }
                else
                {
                    _analysisInfoText.text = "Подсказки Minimax (+10 победа ИИ, 0 ничья, -10 ваша победа)";
                }
            }
        }

        private void ClearScoreHints()
        {
            for (int i = 0; i < _cellViews.Length; i++)
            {
                _cellViews[i].SetScoreHint(false, null, false);
            }
        }

        private void SetBoardInteractable(bool interactable)
        {
            for (int i = 0; i < _cellViews.Length; i++)
            {
                _cellViews[i].SetInteractable(interactable, _humanMark);
            }
        }

        private void SetStatus(string message, Color dotColor, bool showDot)
        {
            _statusText.text = message;
            _statusDot.gameObject.SetActive(showDot);
            _statusDot.color = dotColor;

            float logicalWidth = Mathf.Clamp(_statusText.preferredWidth / FontOversample, 48f, 240f);
            _statusDot.rectTransform.anchoredPosition = new Vector2(-logicalWidth * 0.5f - 14f, 0f);
        }

        private void UpdateScoreLabels()
        {
            string hSymbol = _humanMark == BoardMark.X ? "X" : "O";
            string aSymbol = _aiMark == BoardMark.X ? "X" : "O";

            _humanScoreLabel.text = $"ВЫ ({hSymbol})";
            _aiScoreLabel.text = $"ИИ ({aSymbol})";

            _humanScoreValue.text = _humanWins.ToString();
            _drawScoreValue.text = _draws.ToString();
            _aiScoreValue.text = _aiWins.ToString();

            _humanScoreValue.color = _humanMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
            _aiScoreValue.color = _aiMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
        }

        private void UpdateSideSelectorVisuals()
        {
            bool humanIsX = _humanMark == BoardMark.X;
            _sideXBtnBg.color = humanIsX ? _palette.PillActive : Color.clear;
            _sideXBtnText.color = humanIsX ? _palette.MarkX : _palette.TextSecondary;

            _sideOBtnBg.color = !humanIsX ? _palette.PillActive : Color.clear;
            _sideOBtnText.color = !humanIsX ? _palette.MarkO : _palette.TextSecondary;
        }

        private void ApplyTheme(ThemePalette palette)
        {
            _palette = palette;

            if (_mainCamera != null)
            {
                _mainCamera.backgroundColor = palette.Background;
            }

            _bgImage.color = palette.Background;
            _bgGlowImage.color = palette.BackgroundGlow;
            _particles.ApplyTheme(palette);

            _analysisBtnBg.color = _showAnalysis ? palette.PillActive : palette.PillSurface;
            _analysisBtnIcon.color = _showAnalysis ? palette.MarkO : palette.TextSecondary;

            _soundBtnBg.color = palette.PillSurface;
            _soundBtnIcon.color = _audio.IsMuted ? palette.TextMuted : palette.TextPrimary;

            _themeBtnBg.color = palette.PillSurface;
            _themeBtnIcon.color = palette.TextPrimary;

            _scoreCardBg.color = palette.BoardSurface;
            _scoreCardBorder.color = palette.BoardBorder;
            _humanScoreLabel.color = palette.TextSecondary;
            _drawScoreLabel.color = palette.TextSecondary;
            _aiScoreLabel.color = palette.TextSecondary;

            _humanScoreValue.color = _humanMark == BoardMark.X ? palette.MarkX : palette.MarkO;
            _drawScoreValue.color = palette.TextPrimary;
            _aiScoreValue.color = _aiMark == BoardMark.X ? palette.MarkX : palette.MarkO;

            _statusText.color = palette.TextPrimary;
            _analysisInfoText.color = palette.TextSecondary;

            _boardShadow.color = palette.ShadowColor;
            _boardBg.color = palette.BoardSurface;
            _boardBorder.color = palette.BoardBorder;

            for (int i = 0; i < _cellViews.Length; i++)
            {
                _cellViews[i].ApplyTheme(palette);
            }

            _sidePillBg.color = palette.PillSurface;
            UpdateSideSelectorVisuals();

            _resetBtnBg.color = palette.ButtonPrimary;
            _resetBtnText.color = palette.ButtonPrimaryText;
            _resetBtnIcon.color = palette.ButtonPrimaryText;

            if (_isGameOver && _winLineRt.gameObject.activeSelf)
            {
                CellPlayer winner = MinimaxAI.CheckWinner(_state, out _);
                Color winColor = winner == CellPlayer.AI
                    ? (_aiMark == BoardMark.X ? palette.MarkX : palette.MarkO)
                    : (_humanMark == BoardMark.X ? palette.MarkX : palette.MarkO);
                _winLineImg.color = winColor;
            }
        }

        #endregion
    }
}
