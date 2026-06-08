using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Task3
{
    public enum Tool { Select, DrawLine, DrawCircle, DrawPolygon, DrawRectangle }

    public enum DragType { None, LineP1, LineP2, CircleCenter, CircleEdge, PolygonVertex, PolygonEdge, PolygonBody, RectCorner, RectEdge, RectBody }

    public class Shape
    {
        public string ColorHex { get; set; } = "#000000";
        public int Thickness { get; set; } = 1;

        public Color GetColor()
        {
            try { return (Color)ColorConverter.ConvertFromString(ColorHex); }
            catch { return Colors.Black; }
        }

        public void SetColor(Color c) => ColorHex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    public class LineShape : Shape
    {
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }
    }

    public class CircleShape : Shape
    {
        public int CX { get; set; }
        public int CY { get; set; }
        public int R { get; set; }
    }

    public class PolygonShape : Shape
    {
        public List<int[]> Vertices { get; set; } = new();

        public string FillColorHex { get; set; } = null;
        public string FillImageFile { get; set; } = null;

        [System.Text.Json.Serialization.JsonIgnore]
        public byte[] FillImagePixels { get; set; } = null;
        [System.Text.Json.Serialization.JsonIgnore]
        public int FillImageWidth { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int FillImageHeight { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public byte[] FillImageRawBytes { get; set; } = null; // original file bytes for copying on save

        public Color? GetFillColor()
        {
            if (string.IsNullOrEmpty(FillColorHex)) return null;
            try { return (Color)ColorConverter.ConvertFromString(FillColorHex); }
            catch { return null; }
        }

        public bool HasFill => !string.IsNullOrEmpty(FillColorHex) || FillImagePixels != null;
    }

    public class RectangleShape : Shape
    {
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public int Left => Math.Min(X1, X2);
        [System.Text.Json.Serialization.JsonIgnore]
        public int Right => Math.Max(X1, X2);
        [System.Text.Json.Serialization.JsonIgnore]
        public int Top => Math.Min(Y1, Y2);
        [System.Text.Json.Serialization.JsonIgnore]
        public int Bottom => Math.Max(Y1, Y2);
    }

    public class ClipRelation
    {
        public int PolygonIndex { get; set; }
        public int RectangleIndex { get; set; }
    }

    public class DragState
    {
        public Shape Shape;
        public DragType Type;
        public int Index;

        public int MouseStartX, MouseStartY;

        public int OrigX1, OrigY1, OrigX2, OrigY2;
        public List<int[]> OrigVertices;
    }

    public class SaveFile
    {
        public List<LineShape> Lines { get; set; } = new();
        public List<CircleShape> Circles { get; set; } = new();
        public List<PolygonShape> Polygons { get; set; } = new();
        public List<RectangleShape> Rectangles { get; set; } = new();
        public List<ClipRelation> ClipRelations { get; set; } = new();
    }
}
