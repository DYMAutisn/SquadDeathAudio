using System;

namespace SquadDeathAudio
{
    // Pixel coordinates, independent of IMGUI so clamping can be tested offline.
    internal struct PanelBounds
    {
        public int X, Y, Width, Height;
        public const int Left = 1, Right = 2, Top = 4, Bottom = 8, Move = 16;
        public const int BaseWidth = 468, BaseHeight = 320;
        private const int MinWidth = 400, MinHeight = 280;

        private static int Clamp(int n, int min, int max) { return Math.Min(max, Math.Max(min, n)); }

        public static int FitText(int requested, float width, float height, float textWidth, float textHeight)
        {
            if (textWidth <= 0 || textHeight <= 0) return requested;
            float scale = Math.Min((width - 3) / textWidth, (height - 1) / textHeight);
            return scale >= 1 ? requested : Clamp((int)(requested * scale), 10, requested);
        }

        public static PanelBounds Load(string value, int sw, int sh)
        {
            PanelBounds b = new PanelBounds();
            string[] parts = value.Split(',');
            if (parts.Length != 4 || !int.TryParse(parts[0], out b.X) || !int.TryParse(parts[1], out b.Y) ||
                !int.TryParse(parts[2], out b.Width) || !int.TryParse(parts[3], out b.Height) || b.Width <= 0 || b.Height <= 0)
            {
                b.Width = BaseWidth;
                b.Height = BaseHeight;
                b.X = (sw - BaseWidth) / 2;
                b.Y = (sh - BaseHeight) / 2;
            }
            return b.Fit(sw, sh);
        }

        public PanelBounds Fit(int sw, int sh)
        {
            var b = this;
            b.Width = Clamp(Width, MinWidth, sw);
            b.Height = Clamp(Height, MinHeight, sh);
            b.X = Clamp(X, 0, sw - b.Width);
            b.Y = Clamp(Y, 0, sh - b.Height);
            return b;
        }

        public PanelBounds Drag(int mode, int dx, int dy, int sw, int sh)
        {
            var b = Fit(sw, sh);
            if (mode == Move)
            {
                b.X += dx; b.Y += dy;
                return b.Fit(sw, sh);
            }
            if ((mode & Left) != 0) { int d = Clamp(dx, -b.X, Math.Max(0, b.Width - MinWidth)); b.X += d; b.Width -= d; }
            if ((mode & Top) != 0) { int d = Clamp(dy, -b.Y, Math.Max(0, b.Height - MinHeight)); b.Y += d; b.Height -= d; }
            if ((mode & Right) != 0) b.Width = Clamp(b.Width + dx, MinWidth, sw - b.X);
            if ((mode & Bottom) != 0) b.Height = Clamp(b.Height + dy, MinHeight, sh - b.Y);
            return b;
        }

        public override string ToString() { return string.Format("{0},{1},{2},{3}", X, Y, Width, Height); }
    }
}
