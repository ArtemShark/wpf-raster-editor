using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Task3
{
    public static class Drawing
    {
        public static void SymmetricMidpointLine(PixelCanvas canvas, int x1, int y1, int x2, int y2, Color color)
        {
            if (x1 == x2 && y1 == y2)
            {
                canvas.SetPixel(x1, y1, color);
                return;
            }
            // If line is more vertical than horizontal, swap x<->y so we iterate along longer axis
            bool steep = Math.Abs(y2 - y1) > Math.Abs(x2 - x1);
            if (steep) { Swap(ref x1, ref y1); Swap(ref x2, ref y2); }

            // Always draw left to right
            if (x1 > x2) { Swap(ref x1, ref x2); Swap(ref y1, ref y2); }

            int dx = x2 - x1;
            int dy = Math.Abs(y2 - y1);
            int yStep = (y1 < y2) ? 1 : -1;

            int d = 2 * dy - dx;
            int dE = 2 * dy;
            int dNE = 2 * (dy - dx);

            int xf = x1, yf = y1;
            int xb = x2, yb = y2;

            PutPixel(canvas, xf, yf, steep, color);
            PutPixel(canvas, xb, yb, steep, color);

            while (xf < xb)
            {
                xf++;
                xb--;

                if (d < 0)
                {
                    d += dE;
                }
                else
                {
                    d += dNE;
                    yf += yStep;
                    yb -= yStep;
                }

                PutPixel(canvas, xf, yf, steep, color);
                PutPixel(canvas, xb, yb, steep, color);
            }
        }

        private static void PutPixel(PixelCanvas canvas, int x, int y, bool steep, Color color)
        {
            if (steep)
                canvas.SetPixel(y, x, color);
            else
                canvas.SetPixel(x, y, color);
        }

        public static void ThickLine(PixelCanvas canvas, int x1, int y1, int x2, int y2, Color color, int thickness)
        {
            if (thickness % 2 == 0) thickness++;
            if (thickness <= 1)
            {
                SymmetricMidpointLine(canvas, x1, y1, x2, y2, color);
                return;
            }

            bool[,] brush = MakeCircleBrush(thickness);
            int half = thickness / 2;

            if (x1 == x2 && y1 == y2)
            {
                StampBrush(canvas, x1, y1, brush, thickness, half, color);
                return;
            }


            bool steep = Math.Abs(y2 - y1) > Math.Abs(x2 - x1);
            if (steep) { Swap(ref x1, ref y1); Swap(ref x2, ref y2); }
            if (x1 > x2) { Swap(ref x1, ref x2); Swap(ref y1, ref y2); }

            int dx = x2 - x1;
            int dy = Math.Abs(y2 - y1);
            int yStep = (y1 < y2) ? 1 : -1;

            int d = 2 * dy - dx;
            int dE = 2 * dy;
            int dNE = 2 * (dy - dx);

            int xf = x1, yf = y1;
            int xb = x2, yb = y2;

            StampAt(canvas, xf, yf, steep, brush, thickness, half, color);
            StampAt(canvas, xb, yb, steep, brush, thickness, half, color);

            while (xf < xb)
            {
                xf++;
                xb--;
                if (d < 0)
                    d += dE;
                else
                {
                    d += dNE;
                    yf += yStep;
                    yb -= yStep;
                }
                StampAt(canvas, xf, yf, steep, brush, thickness, half, color);
                StampAt(canvas, xb, yb, steep, brush, thickness, half, color);
            }
        }

        private static bool[,] MakeCircleBrush(int size)
        {
            bool[,] brush = new bool[size, size];
            int center = size / 2;
            double r2 = (size / 2.0) * (size / 2.0);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double ddx = x - center, ddy = y - center;
                    brush[y, x] = (ddx * ddx + ddy * ddy) <= r2;
                }
            return brush;
        }

        // Paste brush pattern centered at (cx, cy)
        private static void StampBrush(PixelCanvas canvas, int cx, int cy, bool[,] brush, int size, int half, Color color)
        {
            for (int by = 0; by < size; by++)
                for (int bx = 0; bx < size; bx++)
                    if (brush[by, bx])
                        canvas.SetPixel(cx + bx - half, cy + by - half, color);
        }

        // Stamps brush with steep coordinate handling
        private static void StampAt(PixelCanvas canvas, int x, int y, bool steep, bool[,] brush, int size, int half, Color color)
        {
            if (steep)
                StampBrush(canvas, y, x, brush, size, half, color);
            else
                StampBrush(canvas, x, y, brush, size, half, color);
        }

        public static void MidpointCircle(PixelCanvas canvas, int cx, int cy, int radius, Color color)
        {
            if (radius <= 0)
            {
                canvas.SetPixel(cx, cy, color);
                return;
            }

            int d = 1 - radius;
            int x = 0;
            int y = radius;

            PlotCircle8(canvas, cx, cy, x, y, color);

            while (y > x)
            {
                if (d < 0)
                    d += 2 * x + 3;
                else
                {
                    d += 2 * x - 2 * y + 5;
                    y--;
                }
                x++;
                PlotCircle8(canvas, cx, cy, x, y, color);
            }
        }

        private static void PlotCircle8(PixelCanvas canvas, int cx, int cy, int x, int y, Color color)
        {
            canvas.SetPixel(cx + x, cy + y, color);
            canvas.SetPixel(cx + y, cy + x, color);
            canvas.SetPixel(cx - x, cy + y, color);
            canvas.SetPixel(cx - y, cy + x, color);
            canvas.SetPixel(cx + x, cy - y, color);
            canvas.SetPixel(cx + y, cy - x, color);
            canvas.SetPixel(cx - x, cy - y, color);
            canvas.SetPixel(cx - y, cy - x, color);
        }


        public static void WuLine(PixelCanvas canvas, int x1, int y1, int x2, int y2, Color color)
        {
            if (x1 == x2 && y1 == y2)
            {
                canvas.SetPixel(x1, y1, color);
                return;
            }

            bool steep = Math.Abs(y2 - y1) > Math.Abs(x2 - x1);
            if (steep) { Swap(ref x1, ref y1); Swap(ref x2, ref y2); }
            if (x1 > x2) { Swap(ref x1, ref x2); Swap(ref y1, ref y2); }

            int dx = x2 - x1;
            int dy = y2 - y1;
            double m = (dx == 0) ? 1.0 : (double)dy / dx;

            double y = y1;
            for (int x = x1; x <= x2; x++)
            {
                int iy = (int)Math.Floor(y);
                double frac = y - iy;

                if (steep)
                {
                    canvas.SetPixelAlpha(iy, x, color, 1.0 - frac);
                    if (frac > 0.001)
                        canvas.SetPixelAlpha(iy + 1, x, color, frac);
                }
                else
                {
                    canvas.SetPixelAlpha(x, iy, color, 1.0 - frac);
                    if (frac > 0.001)
                        canvas.SetPixelAlpha(x, iy + 1, color, frac);
                }
                y += m;
            }
        }

        public static void WuCircle(PixelCanvas canvas, int cx, int cy, int radius, Color color)
        {
            if (radius <= 0)
            {
                canvas.SetPixel(cx, cy, color);
                return;
            }

            double r2 = (double)radius * radius;
            int x = radius;
            int y = 0;

            PlotWuCircle8(canvas, cx, cy, x, y, color, 1.0, 0.0);

            while (x > y)
            {
                y++;
                double xReal = Math.Sqrt(r2 - (double)y * y);
                x = (int)Math.Ceiling(xReal);

                double T = x - xReal;
                PlotWuCircle8(canvas, cx, cy, x, y, color, 1.0 - T, T);
            }
        }

        private static void PlotWuCircle8(PixelCanvas canvas, int cx, int cy, int x, int y, Color color, double outerAlpha, double innerAlpha)
        {
            canvas.SetPixelAlpha(cx + x, cy + y, color, outerAlpha);
            canvas.SetPixelAlpha(cx + x - 1, cy + y, color, innerAlpha);

            canvas.SetPixelAlpha(cx + y, cy + x, color, outerAlpha);
            canvas.SetPixelAlpha(cx + y, cy + x - 1, color, innerAlpha);

            canvas.SetPixelAlpha(cx - y, cy + x, color, outerAlpha);
            canvas.SetPixelAlpha(cx - y, cy + x - 1, color, innerAlpha);

            canvas.SetPixelAlpha(cx - x, cy + y, color, outerAlpha);
            canvas.SetPixelAlpha(cx - x + 1, cy + y, color, innerAlpha);

            canvas.SetPixelAlpha(cx - x, cy - y, color, outerAlpha);
            canvas.SetPixelAlpha(cx - x + 1, cy - y, color, innerAlpha);

            canvas.SetPixelAlpha(cx - y, cy - x, color, outerAlpha);
            canvas.SetPixelAlpha(cx - y, cy - x + 1, color, innerAlpha);

            canvas.SetPixelAlpha(cx + y, cy - x, color, outerAlpha);
            canvas.SetPixelAlpha(cx + y, cy - x + 1, color, innerAlpha);

            canvas.SetPixelAlpha(cx + x, cy - y, color, outerAlpha);
            canvas.SetPixelAlpha(cx + x - 1, cy - y, color, innerAlpha);
        }

        public static (int cx1, int cy1, int cx2, int cy2)? LiangBarskyClip(int x1, int y1, int x2, int y2, int xmin, int ymin, int xmax, int ymax)
        {
            double dx = x2 - x1;
            double dy = y2 - y1;
            double tE = 0.0, tL = 1.0;

            if (!ClipTest(-dx, x1 - xmin, ref tE, ref tL)) return null;
            if (!ClipTest(dx, xmax - x1, ref tE, ref tL)) return null;
            if (!ClipTest(-dy, y1 - ymin, ref tE, ref tL)) return null;
            if (!ClipTest(dy, ymax - y1, ref tE, ref tL)) return null;

            if (tE > tL) return null;

            int cx1 = (int)Math.Round(x1 + dx * tE);
            int cy1 = (int)Math.Round(y1 + dy * tE);
            int cx2 = (int)Math.Round(x1 + dx * tL);
            int cy2 = (int)Math.Round(y1 + dy * tL);

            return (cx1, cy1, cx2, cy2);
        }

        private static bool ClipTest(double p, double q, ref double tE, ref double tL)
        {
            if (Math.Abs(p) < 1e-10) // parallel to this edge
                return q >= 0;        

            double t = q / p;
            if (p < 0)
            {
                if (t > tL) return false;
                if (t > tE) tE = t;
            }
            else
            {
                if (t < tE) return false;
                if (t < tL) tL = t;
            }
            return true;
        }

        private struct EdgeEntry
        {
            public int YMax;
            public double X;       
            public double InvSlope; 
        }

        public static void ScanLineFill(PixelCanvas canvas, List<int[]> vertices, Color fillColor, byte[] imagePixels = null, int imgW = 0, int imgH = 0)
        {
            int n = vertices.Count;
            if (n < 3) return;

            int yMin = int.MaxValue, yMax = int.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (vertices[i][1] < yMin) yMin = vertices[i][1];
                if (vertices[i][1] > yMax) yMax = vertices[i][1];
            }
            if (yMin >= yMax) return;

            if (yMin < 0) yMin = 0;
            if (yMax > canvas.Height) yMax = canvas.Height;

            int bucketCount = yMax - yMin + 1;

            // Edge Table
            var ET = new List<EdgeEntry>[bucketCount];
            for (int i = 0; i < bucketCount; i++)
                ET[i] = new List<EdgeEntry>();

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int x1 = vertices[i][0], y1 = vertices[i][1];
                int x2 = vertices[next][0], y2 = vertices[next][1];

                if (y1 == y2) continue; 

                int eYmin, eYmax;
                double eX;
                double invSlope = (double)(x2 - x1) / (y2 - y1);

                if (y1 < y2)
                {
                    eYmin = y1;
                    eYmax = y2;
                    eX = x1;
                }
                else
                {
                    eYmin = y2;
                    eYmax = y1;
                    eX = x2;
                }

                if (eYmax <= yMin || eYmin >= yMax) continue;

                int bucket = eYmin - yMin;
                if (bucket < 0)
                {
                    eX += (yMin - eYmin) * invSlope;
                    ET[0].Add(new EdgeEntry { YMax = eYmax, X = eX, InvSlope = invSlope });
                }
                else if (bucket < bucketCount)
                {
                    ET[bucket].Add(new EdgeEntry { YMax = eYmax, X = eX, InvSlope = invSlope });
                }
            }

            // Active Edge Table
            var AET = new List<EdgeEntry>();

            for (int y = yMin; y < yMax; y++)
            {
                int bucket = y - yMin;
                if (bucket >= 0 && bucket < bucketCount && ET[bucket].Count > 0)
                    AET.AddRange(ET[bucket]);

                AET.Sort((a, b) => a.X.CompareTo(b.X));

                if (y >= 0 && y < canvas.Height)
                {
                    for (int i = 0; i + 1 < AET.Count; i += 2)
                    {
                        int xStart = (int)Math.Ceiling(AET[i].X);
                        int xEnd = (int)Math.Floor(AET[i + 1].X);
                        if (xStart < 0) xStart = 0;
                        if (xEnd >= canvas.Width) xEnd = canvas.Width - 1;

                        for (int x = xStart; x <= xEnd; x++)
                        {
                            if (imagePixels != null && imgW > 0 && imgH > 0)
                            {
                                int ix = ((x % imgW) + imgW) % imgW;
                                int iy = ((y % imgH) + imgH) % imgH;
                                int pi = (iy * imgW + ix) * 4;
                                if (pi + 2 < imagePixels.Length)
                                {
                                    Color c = Color.FromRgb(imagePixels[pi + 2], imagePixels[pi + 1], imagePixels[pi]);
                                    canvas.SetPixel(x, y, c);
                                }
                            }
                            else
                            {
                                canvas.SetPixel(x, y, fillColor);
                            }
                        }
                    }
                }

                AET.RemoveAll(e => e.YMax == y + 1);
                for (int i = 0; i < AET.Count; i++)
                {
                    var e = AET[i];
                    AET[i] = new EdgeEntry { YMax = e.YMax, X = e.X + e.InvSlope, InvSlope = e.InvSlope };
                }
            }
        }

        private static void Swap(ref int a, ref int b)
        {
            int t = a; a = b; b = t;
        }
    }
}
