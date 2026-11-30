using UnityEngine;

namespace TicTacToe.Visuals
{
    /// <summary>
    /// Immutable color palette defining a minimalist visual theme.
    /// </summary>
    public sealed class ThemePalette
    {
        public string Name { get; }
        public Color Background { get; }
        public Color BackgroundGlow { get; }
        public Color BoardSurface { get; }
        public Color BoardBorder { get; }
        public Color CellDefault { get; }
        public Color CellHover { get; }
        public Color CellWinTint { get; }
        public Color GridLine { get; }
        public Color MarkX { get; }
        public Color MarkO { get; }
        public Color TextPrimary { get; }
        public Color TextSecondary { get; }
        public Color TextMuted { get; }
        public Color PillSurface { get; }
        public Color PillActive { get; }
        public Color ButtonPrimary { get; }
        public Color ButtonPrimaryHover { get; }
        public Color ButtonPrimaryText { get; }
        public Color ShadowColor { get; }
        public Color ParticleColor { get; }
        public Color DrawAccent { get; }

        private ThemePalette(
            string name,
            Color background,
            Color backgroundGlow,
            Color boardSurface,
            Color boardBorder,
            Color cellDefault,
            Color cellHover,
            Color cellWinTint,
            Color gridLine,
            Color markX,
            Color markO,
            Color textPrimary,
            Color textSecondary,
            Color textMuted,
            Color pillSurface,
            Color pillActive,
            Color buttonPrimary,
            Color buttonPrimaryHover,
            Color buttonPrimaryText,
            Color shadowColor,
            Color particleColor,
            Color drawAccent)
        {
            Name = name;
            Background = background;
            BackgroundGlow = backgroundGlow;
            BoardSurface = boardSurface;
            BoardBorder = boardBorder;
            CellDefault = cellDefault;
            CellHover = cellHover;
            CellWinTint = cellWinTint;
            GridLine = gridLine;
            MarkX = markX;
            MarkO = markO;
            TextPrimary = textPrimary;
            TextSecondary = textSecondary;
            TextMuted = textMuted;
            PillSurface = pillSurface;
            PillActive = pillActive;
            ButtonPrimary = buttonPrimary;
            ButtonPrimaryHover = buttonPrimaryHover;
            ButtonPrimaryText = buttonPrimaryText;
            ShadowColor = shadowColor;
            ParticleColor = particleColor;
            DrawAccent = drawAccent;
        }

        public static readonly ThemePalette Dark = new ThemePalette(
            name: "Obsidian",
            background: Hex("#0D0F15"),
            backgroundGlow: Hex("#182034", 0.55f),
            boardSurface: Hex("#151923"),
            boardBorder: Hex("#252B3B"),
            cellDefault: Hex("#1A1F2C"),
            cellHover: Hex("#222839"),
            cellWinTint: Hex("#232A3C"),
            gridLine: Hex("#252B3C"),
            markX: Hex("#FF6B6B"),
            markO: Hex("#4ECDC4"),
            textPrimary: Hex("#F1F5F9"),
            textSecondary: Hex("#8B95A8"),
            textMuted: Hex("#545F73"),
            pillSurface: Hex("#1A1F2B"),
            pillActive: Hex("#283044"),
            buttonPrimary: Hex("#F1F5F9"),
            buttonPrimaryHover: Hex("#FFFFFF"),
            buttonPrimaryText: Hex("#0D0F15"),
            shadowColor: new Color(0f, 0f, 0f, 0.45f),
            particleColor: new Color(1f, 1f, 1f, 0.08f),
            drawAccent: Hex("#E2B86B")
        );

        public static readonly ThemePalette Light = new ThemePalette(
            name: "Paper",
            background: Hex("#F4F3EF"),
            backgroundGlow: Hex("#E2DFD5", 0.7f),
            boardSurface: Hex("#FFFFFF"),
            boardBorder: Hex("#E4E1D8"),
            cellDefault: Hex("#F8F7F4"),
            cellHover: Hex("#EEEDE7"),
            cellWinTint: Hex("#ECEAE2"),
            gridLine: Hex("#E4E1D8"),
            markX: Hex("#E54D58"),
            markO: Hex("#1A9B8E"),
            textPrimary: Hex("#16181E"),
            textSecondary: Hex("#646C7A"),
            textMuted: Hex("#9BA3B0"),
            pillSurface: Hex("#E8E6DF"),
            pillActive: Hex("#FFFFFF"),
            buttonPrimary: Hex("#16181E"),
            buttonPrimaryHover: Hex("#2B2F3B"),
            buttonPrimaryText: Hex("#FFFFFF"),
            shadowColor: new Color(0.08f, 0.10f, 0.15f, 0.11f),
            particleColor: new Color(0.09f, 0.10f, 0.13f, 0.06f),
            drawAccent: Hex("#C28E36")
        );

        private static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                color.a = alpha;
                return color;
            }

            return Color.white;
        }
    }
}
