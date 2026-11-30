using System;
using System.Collections;
using TicTacToe.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TicTacToe.Visuals
{
    /// <summary>
    /// Controls visual rendering, hover ghost preview, and draw-in animations for a single 3x3 board cell.
    /// </summary>
    public sealed class BoardCellView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private int _index;
        private Action<int> _onClick;
        private Action<int> _onHover;

        private RectTransform _root;
        private Image _bgImage;
        private RectTransform _markRoot;

        // Animated X strokes (using 9-sliced capsule width so rounded caps never squash)
        private RectTransform _xStroke1;
        private RectTransform _xStroke2;
        private Image _xStroke1Img;
        private Image _xStroke2Img;
        private float _xFullLength;
        private float _xThickness;

        // Animated O ring
        private Image _oRingImg;

        // Ghost hover preview
        private GameObject _ghostRoot;
        private Image _ghostX1;
        private Image _ghostX2;
        private Image _ghostO;

        // Optional Minimax score badge
        private Text _scoreBadge;

        private CellPlayer _occupant = CellPlayer.None;
        private BoardMark _displayedMark = BoardMark.X;
        private BoardMark _hoverMark = BoardMark.X;
        private bool _canInteract;
        private bool _isHovered;
        private bool _isWinningCell;
        private bool _isDimmed;

        private ThemePalette _palette = ThemePalette.Dark;
        private Coroutine _placeCoroutine;
        private Coroutine _pulseCoroutine;
        private float _currentScale = 1f;
        private float _targetScale = 1f;
        private float _markAlpha = 1f;
        private float _targetMarkAlpha = 1f;

        public RectTransform RectTransform => _root;

        public void Initialize(
            int index,
            ProceduralAssets assets,
            Font font,
            float cellSize,
            Action<int> onClick,
            Action<int> onHover)
        {
            _index = index;
            _onClick = onClick;
            _onHover = onHover;
            _root = GetComponent<RectTransform>();

            _bgImage = gameObject.AddComponent<Image>();
            _bgImage.sprite = assets.RoundedRect;
            _bgImage.type = Image.Type.Sliced;
            _bgImage.raycastTarget = true;

            // Mark container
            var markGo = new GameObject("MarkRoot", typeof(RectTransform));
            _markRoot = markGo.GetComponent<RectTransform>();
            _markRoot.SetParent(_root, false);
            _markRoot.anchorMin = Vector2.zero;
            _markRoot.anchorMax = Vector2.one;
            _markRoot.offsetMin = Vector2.zero;
            _markRoot.offsetMax = Vector2.zero;

            float span = cellSize * 0.44f;
            float half = span * 0.5f;
            _xFullLength = Mathf.Sqrt(2f) * span;
            _xThickness = Mathf.Max(7.5f, cellSize * 0.068f);

            (_xStroke1, _xStroke1Img) = CreateXStroke("X_Stroke1", _markRoot, assets.CapsuleLine, new Vector2(-half, half), -45f);
            (_xStroke2, _xStroke2Img) = CreateXStroke("X_Stroke2", _markRoot, assets.CapsuleLine, new Vector2(half, half), -135f);

            var oGo = new GameObject("O_Ring", typeof(RectTransform), typeof(Image));
            var oRt = oGo.GetComponent<RectTransform>();
            oRt.SetParent(_markRoot, false);
            oRt.anchorMin = new Vector2(0.5f, 0.5f);
            oRt.anchorMax = new Vector2(0.5f, 0.5f);
            oRt.sizeDelta = new Vector2(cellSize * 0.62f, cellSize * 0.62f);

            _oRingImg = oGo.GetComponent<Image>();
            _oRingImg.sprite = assets.RingO;
            _oRingImg.type = Image.Type.Filled;
            _oRingImg.fillMethod = Image.FillMethod.Radial360;
            _oRingImg.fillOrigin = (int)Image.Origin360.Top;
            _oRingImg.fillClockwise = true;
            _oRingImg.fillAmount = 0f;
            _oRingImg.raycastTarget = false;

            // Ghost preview
            _ghostRoot = new GameObject("GhostPreview", typeof(RectTransform));
            var ghostRt = _ghostRoot.GetComponent<RectTransform>();
            ghostRt.SetParent(_root, false);
            ghostRt.anchorMin = Vector2.zero;
            ghostRt.anchorMax = Vector2.one;
            ghostRt.offsetMin = Vector2.zero;
            ghostRt.offsetMax = Vector2.zero;

            (var gx1Rt, var gx1Img) = CreateXStroke("GhostX1", ghostRt, assets.CapsuleLine, new Vector2(-half, half), -45f);
            gx1Rt.sizeDelta = new Vector2(_xFullLength, _xThickness);
            _ghostX1 = gx1Img;
            _ghostX1.raycastTarget = false;

            (var gx2Rt, var gx2Img) = CreateXStroke("GhostX2", ghostRt, assets.CapsuleLine, new Vector2(half, half), -135f);
            gx2Rt.sizeDelta = new Vector2(_xFullLength, _xThickness);
            _ghostX2 = gx2Img;
            _ghostX2.raycastTarget = false;

            var goGhostO = new GameObject("GhostO", typeof(RectTransform), typeof(Image));
            var goGhostORt = goGhostO.GetComponent<RectTransform>();
            goGhostORt.SetParent(ghostRt, false);
            goGhostORt.anchorMin = new Vector2(0.5f, 0.5f);
            goGhostORt.anchorMax = new Vector2(0.5f, 0.5f);
            goGhostORt.sizeDelta = new Vector2(cellSize * 0.62f, cellSize * 0.62f);
            _ghostO = goGhostO.GetComponent<Image>();
            _ghostO.sprite = assets.RingO;
            _ghostO.raycastTarget = false;
            _ghostRoot.SetActive(false);

            // Optional Minimax evaluation badge (2x oversampled for crisp text)
            var badgeGo = new GameObject("ScoreBadge", typeof(RectTransform), typeof(Text));
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.SetParent(_root, false);
            badgeRt.anchorMin = new Vector2(1f, 0f);
            badgeRt.anchorMax = new Vector2(1f, 0f);
            badgeRt.pivot = new Vector2(1f, 0f);
            badgeRt.anchoredPosition = new Vector2(-8f, 6f);
            badgeRt.sizeDelta = new Vector2(96f, 36f);
            badgeRt.localScale = new Vector3(0.5f, 0.5f, 1f);

            _scoreBadge = badgeGo.GetComponent<Text>();
            _scoreBadge.font = font;
            _scoreBadge.fontSize = 26;
            _scoreBadge.fontStyle = FontStyle.Bold;
            _scoreBadge.alignment = TextAnchor.LowerRight;
            _scoreBadge.raycastTarget = false;
            _scoreBadge.gameObject.SetActive(false);

            ClearImmediate();
        }

        private (RectTransform rt, Image img) CreateXStroke(
            string name,
            RectTransform parent,
            Sprite capsuleSprite,
            Vector2 startAnchorPos,
            float angleDeg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = startAnchorPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            rt.sizeDelta = new Vector2(_xThickness, _xThickness);

            var img = go.GetComponent<Image>();
            img.sprite = capsuleSprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return (rt, img);
        }

        public void ApplyTheme(ThemePalette palette)
        {
            _palette = palette;
            RefreshColorsImmediate();
        }

        public void SetInteractable(bool interactable, BoardMark humanMark)
        {
            _canInteract = interactable;
            _hoverMark = humanMark;
            UpdateGhostVisibility();
        }

        public void ClearImmediate()
        {
            StopAnim();
            _occupant = CellPlayer.None;
            _isWinningCell = false;
            _isDimmed = false;
            _targetScale = 1f;
            _currentScale = 1f;
            _markAlpha = 1f;
            _targetMarkAlpha = 1f;
            _root.localScale = Vector3.one;
            _markRoot.localScale = Vector3.one;

            _xStroke1.gameObject.SetActive(false);
            _xStroke2.gameObject.SetActive(false);
            _oRingImg.gameObject.SetActive(false);
            _oRingImg.fillAmount = 0f;

            UpdateGhostVisibility();
            RefreshColorsImmediate();
        }

        public void SetMarkAnimated(CellPlayer player, BoardMark mark)
        {
            _occupant = player;
            _displayedMark = mark;
            _isHovered = false;
            UpdateGhostVisibility();

            StopAnim();
            _placeCoroutine = StartCoroutine(AnimatePlaceMark(mark));
        }

        public void SetWinHighlight(bool isWinnerCell)
        {
            _isWinningCell = isWinnerCell;
            _isDimmed = !isWinnerCell && _occupant != CellPlayer.None;
            _targetMarkAlpha = _isDimmed ? 0.30f : 1f;

            if (isWinnerCell)
            {
                if (_pulseCoroutine != null)
                {
                    StopCoroutine(_pulseCoroutine);
                }

                _pulseCoroutine = StartCoroutine(AnimateWinPulse());
            }
        }

        public void SetDrawDim()
        {
            _isWinningCell = false;
            _isDimmed = true;
            _targetMarkAlpha = 0.62f;
        }

        public void SetScoreHint(bool visible, int? score, bool isBest)
        {
            if (!visible || !score.HasValue || _occupant != CellPlayer.None)
            {
                _scoreBadge.gameObject.SetActive(false);
                return;
            }

            _scoreBadge.gameObject.SetActive(true);
            int val = score.Value;
            _scoreBadge.text = val > 0 ? $"+{val}" : val.ToString();
            if (isBest)
            {
                _scoreBadge.color = _palette.MarkO;
            }
            else if (val < 0)
            {
                _scoreBadge.color = _palette.MarkX;
            }
            else
            {
                _scoreBadge.color = _palette.TextSecondary;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            if (_canInteract && _occupant == CellPlayer.None)
            {
                _targetScale = 1.03f;
                _onHover?.Invoke(_index);
            }

            UpdateGhostVisibility();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _targetScale = 1f;
            UpdateGhostVisibility();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_canInteract || _occupant != CellPlayer.None)
            {
                return;
            }

            _onClick?.Invoke(_index);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Smooth scale interpolation
            if (!Mathf.Approximately(_currentScale, _targetScale))
            {
                _currentScale = Mathf.Lerp(_currentScale, _targetScale, 1f - Mathf.Exp(-18f * dt));
                _root.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }

            // Smooth background color interpolation
            Color targetBg = GetTargetBackgroundColor();
            _bgImage.color = Color.Lerp(_bgImage.color, targetBg, 1f - Mathf.Exp(-16f * dt));

            // Smooth alpha fade for dimmed / active marks
            if (!Mathf.Approximately(_markAlpha, _targetMarkAlpha))
            {
                _markAlpha = Mathf.Lerp(_markAlpha, _targetMarkAlpha, 1f - Mathf.Exp(-10f * dt));
                ApplyMarkColor();
            }
        }

        private Color GetTargetBackgroundColor()
        {
            if (_isWinningCell)
            {
                return _palette.CellWinTint;
            }

            if (_isHovered && _canInteract && _occupant == CellPlayer.None)
            {
                return _palette.CellHover;
            }

            return _palette.CellDefault;
        }

        private void RefreshColorsImmediate()
        {
            if (_bgImage != null)
            {
                _bgImage.color = GetTargetBackgroundColor();
            }

            ApplyMarkColor();

            Color ghostXColor = _palette.MarkX;
            ghostXColor.a = 0.17f;
            if (_ghostX1 != null) _ghostX1.color = ghostXColor;
            if (_ghostX2 != null) _ghostX2.color = ghostXColor;

            Color ghostOColor = _palette.MarkO;
            ghostOColor.a = 0.17f;
            if (_ghostO != null) _ghostO.color = ghostOColor;
        }

        private void ApplyMarkColor()
        {
            Color baseColor = _displayedMark == BoardMark.X ? _palette.MarkX : _palette.MarkO;
            baseColor.a *= _markAlpha;

            if (_xStroke1Img != null) _xStroke1Img.color = baseColor;
            if (_xStroke2Img != null) _xStroke2Img.color = baseColor;
            if (_oRingImg != null) _oRingImg.color = baseColor;
        }

        private void UpdateGhostVisibility()
        {
            bool show = _isHovered && _canInteract && _occupant == CellPlayer.None;
            if (_ghostRoot == null) return;

            _ghostRoot.SetActive(show);
            if (show)
            {
                bool showX = _hoverMark == BoardMark.X;
                _ghostX1.gameObject.SetActive(showX);
                _ghostX2.gameObject.SetActive(showX);
                _ghostO.gameObject.SetActive(!showX);
            }
        }

        private void StopAnim()
        {
            if (_placeCoroutine != null)
            {
                StopCoroutine(_placeCoroutine);
                _placeCoroutine = null;
            }

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }
        }

        private IEnumerator AnimatePlaceMark(BoardMark mark)
        {
            _markAlpha = 1f;
            _targetMarkAlpha = 1f;
            ApplyMarkColor();

            // Tactile cell press bounce
            _currentScale = 0.94f;
            _targetScale = 1f;
            _root.localScale = new Vector3(_currentScale, _currentScale, 1f);

            if (mark == BoardMark.X)
            {
                _oRingImg.gameObject.SetActive(false);
                _xStroke1.gameObject.SetActive(true);
                _xStroke2.gameObject.SetActive(false);

                const float strokeDuration = 0.13f;
                const float secondDelay = 0.06f;

                float elapsed = 0f;
                float total = secondDelay + strokeDuration;
                while (elapsed < total)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t1 = EaseOutCubic(Mathf.Clamp01(elapsed / strokeDuration));
                    _xStroke1.sizeDelta = new Vector2(Mathf.Lerp(_xThickness, _xFullLength, t1), _xThickness);

                    if (elapsed >= secondDelay)
                    {
                        if (!_xStroke2.gameObject.activeSelf)
                        {
                            _xStroke2.gameObject.SetActive(true);
                        }

                        float t2 = EaseOutCubic(Mathf.Clamp01((elapsed - secondDelay) / strokeDuration));
                        _xStroke2.sizeDelta = new Vector2(Mathf.Lerp(_xThickness, _xFullLength, t2), _xThickness);
                    }

                    yield return null;
                }

                _xStroke1.sizeDelta = new Vector2(_xFullLength, _xThickness);
                _xStroke2.sizeDelta = new Vector2(_xFullLength, _xThickness);
            }
            else
            {
                _xStroke1.gameObject.SetActive(false);
                _xStroke2.gameObject.SetActive(false);
                _oRingImg.gameObject.SetActive(true);
                _oRingImg.fillAmount = 0f;

                const float duration = 0.24f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(elapsed / duration);
                    _oRingImg.fillAmount = EaseOutCubic(p);

                    float pop = Mathf.LerpUnclamped(0.86f, 1f, EaseOutBack(p));
                    _markRoot.localScale = new Vector3(pop, pop, 1f);
                    yield return null;
                }

                _oRingImg.fillAmount = 1f;
                _markRoot.localScale = Vector3.one;
            }

            _placeCoroutine = null;
        }

        private IEnumerator AnimateWinPulse()
        {
            while (_placeCoroutine != null)
            {
                yield return null;
            }

            const float duration = 0.42f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                float pulse = 1f + Mathf.Sin(p * Mathf.PI) * 0.11f;
                _markRoot.localScale = new Vector3(pulse, pulse, 1f);
                yield return null;
            }

            _markRoot.localScale = Vector3.one;
            _pulseCoroutine = null;
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
