using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Task3
{
    public class PixelCanvas
    {
        public int Width { get; }
        public int Height { get; }
        private byte[] pixels;

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            pixels = new byte[width * height * 4];
        }

        public void SetPixel(int x, int y, Color color)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            int i = (y * Width + x) * 4;
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }

        // Set pixel with alpha blending (for anti-aliasing)
        public void SetPixelAlpha(int x, int y, Color color, double alpha)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            if (alpha <= 0) return;
            if (alpha > 1) alpha = 1;

            int i = (y * Width + x) * 4;
            pixels[i] = (byte)(pixels[i] * (1 - alpha) + color.B * alpha);
            pixels[i + 1] = (byte)(pixels[i + 1] * (1 - alpha) + color.G * alpha);
            pixels[i + 2] = (byte)(pixels[i + 2] * (1 - alpha) + color.R * alpha);
            pixels[i + 3] = 255;
        }

        public void Clear(Color color)
        {
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = color.B;
                pixels[i + 1] = color.G;
                pixels[i + 2] = color.R;
                pixels[i + 3] = 255;
            }
        }

        public void CopyTo(WriteableBitmap bitmap)
        {
            bitmap.WritePixels(new Int32Rect(0, 0, Width, Height), pixels, Width * 4, 0);
        }
    }
}