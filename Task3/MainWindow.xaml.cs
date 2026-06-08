using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Task3
{
    public partial class MainWindow : Window
    {
        const int HitRadius = 12;
        const int ClosePolyDist = 15;
        const int HandleHalf = 4;

        WriteableBitmap bitmap;
        PixelCanvas canvas;

        List<Shape> shapes = new();

        Tool currentTool = Tool.Select;
        Color currentColor = Colors.Black;
        int currentThickness = 1;
        bool antiAliasing = false;

        bool waitingSecondClick = false;
        int startX, startY;

        bool buildingPolygon = false;
        List<int[]> polyPoints = new();

        Shape selectedShape = null;
        DragState drag = null;

        int mouseX, mouseY;

        List<(PolygonShape poly, RectangleShape rect)> clipRelations = new();
        bool clipPickingPolygon = false;
        bool clipPickingRect = false;
        PolygonShape clipPendingPoly = null;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void CanvasBorder_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width < 10 || e.NewSize.Height < 10) return;
            int w = (int)e.NewSize.Width;
            int h = (int)e.NewSize.Height;
            bitmap = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
            canvas = new PixelCanvas(w, h);
            canvasImage.Source = bitmap;
            Redraw();
        }

        void Redraw()
        {
            if (canvas == null || bitmap == null) return;

            canvas.Clear(Colors.White);

            foreach (var s in shapes)
                DrawShape(s);

            DrawClipHighlights();
            
            if (buildingPolygon && polyPoints.Count > 0)
            {
                for (int i = 0; i < polyPoints.Count - 1; i++)
                    Drawing.SymmetricMidpointLine(canvas, polyPoints[i][0], polyPoints[i][1], polyPoints[i + 1][0], polyPoints[i + 1][1], currentColor);
                var last = polyPoints[polyPoints.Count - 1];
                Drawing.SymmetricMidpointLine(canvas, last[0], last[1], mouseX, mouseY, currentColor);
            }

            if (waitingSecondClick)
            {
                if (currentTool == Tool.DrawLine)
                    Drawing.SymmetricMidpointLine(canvas, startX, startY, mouseX, mouseY, currentColor);
                else if (currentTool == Tool.DrawCircle)
                {
                    int r = (int)Math.Round(Dist(startX, startY, mouseX, mouseY));
                    if (r > 0) Drawing.MidpointCircle(canvas, startX, startY, r, currentColor);
                }
                else if (currentTool == Tool.DrawRectangle)
                {
                    DrawRectEdges(Math.Min(startX, mouseX), Math.Min(startY, mouseY), Math.Max(startX, mouseX), Math.Max(startY, mouseY), currentColor, 1);
                }
            }

            if (selectedShape != null)
                DrawHandles(selectedShape);

            canvas.CopyTo(bitmap);
            UpdateButtonStates();
        }

        void DrawShape(Shape shape)
        {
            if (shape is LineShape line)
            {
                if (antiAliasing)
                    Drawing.WuLine(canvas, line.X1, line.Y1, line.X2, line.Y2, line.GetColor());
                else if (line.Thickness > 1)
                    Drawing.ThickLine(canvas, line.X1, line.Y1, line.X2, line.Y2, line.GetColor(), line.Thickness);
                else
                    Drawing.SymmetricMidpointLine(canvas, line.X1, line.Y1, line.X2, line.Y2, line.GetColor());
            }
            else if (shape is CircleShape circle)
            {
                if (antiAliasing)
                    Drawing.WuCircle(canvas, circle.CX, circle.CY, circle.R, circle.GetColor());
                else
                    Drawing.MidpointCircle(canvas, circle.CX, circle.CY, circle.R, circle.GetColor());
            }
            else if (shape is PolygonShape poly)
            {
                if (poly.HasFill)
                {
                    if (poly.FillImagePixels != null && poly.FillImageWidth > 0 && poly.FillImageHeight > 0)
                        Drawing.ScanLineFill(canvas, poly.Vertices, Colors.White, poly.FillImagePixels, poly.FillImageWidth, poly.FillImageHeight);
                    else
                    {
                        Color? fc = poly.GetFillColor();
                        if (fc.HasValue)
                            Drawing.ScanLineFill(canvas, poly.Vertices, fc.Value);
                    }
                }
                DrawPolygonEdges(poly);
            }
            else if (shape is RectangleShape rect)
            {
                DrawRectEdges(rect.Left, rect.Top, rect.Right, rect.Bottom, rect.GetColor(), rect.Thickness);
            }
        }

        void DrawPolygonEdges(PolygonShape poly)
        {
            if (poly.Vertices.Count < 2) return;
            for (int i = 0; i < poly.Vertices.Count; i++)
            {
                int next = (i + 1) % poly.Vertices.Count;
                int x1 = poly.Vertices[i][0], y1 = poly.Vertices[i][1];
                int x2 = poly.Vertices[next][0], y2 = poly.Vertices[next][1];
                if (antiAliasing)
                    Drawing.WuLine(canvas, x1, y1, x2, y2, poly.GetColor());
                else if (poly.Thickness > 1)
                    Drawing.ThickLine(canvas, x1, y1, x2, y2, poly.GetColor(), poly.Thickness);
                else
                    Drawing.SymmetricMidpointLine(canvas, x1, y1, x2, y2, poly.GetColor());
            }
        }

        void DrawRectEdges(int left, int top, int right, int bottom, Color color, int thickness)
        {
            void Edge(int x1, int y1, int x2, int y2)
            {
                if (antiAliasing)
                    Drawing.WuLine(canvas, x1, y1, x2, y2, color);
                else if (thickness > 1)
                    Drawing.ThickLine(canvas, x1, y1, x2, y2, color, thickness);
                else
                    Drawing.SymmetricMidpointLine(canvas, x1, y1, x2, y2, color);
            }
            Edge(left, top, right, top);
            Edge(right, top, right, bottom);
            Edge(right, bottom, left, bottom);
            Edge(left, bottom, left, top);
        }

        void DrawClipHighlights()
        {
            Color highlightColor = Color.FromRgb(0, 200, 0);

            foreach (var (poly, rect) in clipRelations)
            {
                if (!shapes.Contains(poly) || !shapes.Contains(rect)) continue;
                if (poly.Vertices.Count < 2) continue;

                for (int i = 0; i < poly.Vertices.Count; i++)
                {
                    int next = (i + 1) % poly.Vertices.Count;
                    int x1 = poly.Vertices[i][0], y1 = poly.Vertices[i][1];
                    int x2 = poly.Vertices[next][0], y2 = poly.Vertices[next][1];

                    var clipped = Drawing.LiangBarskyClip(x1, y1, x2, y2, rect.Left, rect.Top, rect.Right, rect.Bottom);

                    if (clipped.HasValue)
                    {
                        var c = clipped.Value;
                        Drawing.ThickLine(canvas, c.cx1, c.cy1, c.cx2, c.cy2, highlightColor, 3);
                    }
                }
            }
        }


        void DrawHandles(Shape shape)
        {
            if (shape is LineShape line)
            {
                DrawHandle(line.X1, line.Y1, Colors.DodgerBlue);
                DrawHandle(line.X2, line.Y2, Colors.DodgerBlue);
            }
            else if (shape is CircleShape circle)
            {
                DrawHandle(circle.CX, circle.CY, Colors.DodgerBlue);
                DrawHandle(circle.CX + circle.R, circle.CY, Colors.OrangeRed);
            }
            else if (shape is PolygonShape poly)
            {
                foreach (var v in poly.Vertices)
                    DrawHandle(v[0], v[1], Colors.DodgerBlue);
            }
            else if (shape is RectangleShape rect)
            {
                DrawHandle(rect.Left, rect.Top, Colors.DodgerBlue);
                DrawHandle(rect.Right, rect.Top, Colors.DodgerBlue);
                DrawHandle(rect.Left, rect.Bottom, Colors.DodgerBlue);
                DrawHandle(rect.Right, rect.Bottom, Colors.DodgerBlue);
            }
        }

        void DrawHandle(int x, int y, Color color)
        {
            for (int dy = -HandleHalf; dy <= HandleHalf; dy++)
                for (int dx = -HandleHalf; dx <= HandleHalf; dx++)
                    canvas.SetPixel(x + dx, y + dy, color);
        }


        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var pos = e.GetPosition(canvasImage);
            int x = (int)pos.X, y = (int)pos.Y;
            canvasImage.CaptureMouse();

            if (clipPickingPolygon || clipPickingRect)
            {
                HandleClipClick(x, y);
                return;
            }

            switch (currentTool)
            {
                case Tool.Select:
                    HandleSelect(x, y);
                    break;
                case Tool.DrawLine:
                case Tool.DrawCircle:
                case Tool.DrawRectangle:
                    HandleTwoClickShape(x, y);
                    break;
                case Tool.DrawPolygon:
                    HandlePolygonClick(x, y);
                    break;
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            canvasImage.ReleaseMouseCapture();
            if (drag != null)
            {
                drag = null;
                Redraw();
            }
        }

        private void Canvas_RightClick(object sender, MouseButtonEventArgs e)
        {
            CancelDrawing();
            CancelClipWorkflow();
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            var pos = e.GetPosition(canvasImage);
            mouseX = (int)pos.X;
            mouseY = (int)pos.Y;
            coordsText.Text = $"({mouseX}, {mouseY})";

            if (drag != null && e.LeftButton == MouseButtonState.Pressed)
            {
                ApplyDrag(mouseX, mouseY);
                Redraw();
                return;
            }

            if (waitingSecondClick || buildingPolygon)
                Redraw();
        }

        void HandleTwoClickShape(int x, int y)
        {
            if (!waitingSecondClick)
            {
                waitingSecondClick = true;
                startX = x; startY = y;
                selectedShape = null;
                statusText.Text = currentTool switch
                {
                    Tool.DrawLine => "Click to set line endpoint.",
                    Tool.DrawCircle => "Click to set circle radius.",
                    Tool.DrawRectangle => "Click opposite corner.",
                    _ => ""
                };
            }
            else
            {
                waitingSecondClick = false;

                if (currentTool == Tool.DrawLine)
                {
                    var line = new LineShape { X1 = startX, Y1 = startY, X2 = x, Y2 = y, Thickness = currentThickness };
                    line.SetColor(currentColor);
                    shapes.Add(line);
                    statusText.Text = "Line created.";
                }
                else if (currentTool == Tool.DrawCircle)
                {
                    int r = (int)Math.Round(Dist(startX, startY, x, y));
                    if (r > 0)
                    {
                        var circle = new CircleShape { CX = startX, CY = startY, R = r };
                        circle.SetColor(currentColor);
                        shapes.Add(circle);
                        statusText.Text = "Circle created.";
                    }
                }
                else if (currentTool == Tool.DrawRectangle)
                {
                    if (startX != x || startY != y)
                    {
                        var rect = new RectangleShape { X1 = startX, Y1 = startY, X2 = x, Y2 = y, Thickness = currentThickness };
                        rect.SetColor(currentColor);
                        shapes.Add(rect);
                        statusText.Text = "Rectangle created.";
                    }
                }
                Redraw();
            }
        }


        void HandlePolygonClick(int x, int y)
        {
            if (buildingPolygon && polyPoints.Count >= 3)
            {
                if (Dist(x, y, polyPoints[0][0], polyPoints[0][1]) < ClosePolyDist)
                {
                    var poly = new PolygonShape { Thickness = currentThickness };
                    poly.SetColor(currentColor);
                    poly.Vertices = polyPoints.Select(v => new int[] { v[0], v[1] }).ToList();
                    shapes.Add(poly);

                    buildingPolygon = false;
                    polyPoints.Clear();
                    statusText.Text = "Polygon created.";
                    Redraw();
                    return;
                }
            }

            buildingPolygon = true;
            polyPoints.Add(new int[] { x, y });
            selectedShape = null;
            statusText.Text = $"Polygon: {polyPoints.Count} vertices. Click near first to close.";
            Redraw();
        }

        void HandleSelect(int x, int y)
        {
            var hit = HitTest(x, y);

            if (hit.shape == null)
            {
                selectedShape = null;
                statusText.Text = "Nothing selected.";
                Redraw();
                return;
            }

            selectedShape = hit.shape;

            drag = new DragState
            {
                Shape = hit.shape,
                Type = hit.type,
                Index = hit.index,
                MouseStartX = x,
                MouseStartY = y
            };

            if (hit.shape is LineShape line)
            {
                drag.OrigX1 = line.X1; drag.OrigY1 = line.Y1;
                drag.OrigX2 = line.X2; drag.OrigY2 = line.Y2;
            }
            else if (hit.shape is CircleShape circle)
            {
                drag.OrigX1 = circle.CX; drag.OrigY1 = circle.CY;
                drag.OrigX2 = circle.R;
            }
            else if (hit.shape is PolygonShape poly)
            {
                drag.OrigVertices = poly.Vertices.Select(v => new int[] { v[0], v[1] }).ToList();
            }
            else if (hit.shape is RectangleShape rect)
            {
                drag.OrigX1 = rect.X1; drag.OrigY1 = rect.Y1;
                drag.OrigX2 = rect.X2; drag.OrigY2 = rect.Y2;
            }

            currentColor = hit.shape.GetColor();
            colorPreview.Background = new SolidColorBrush(currentColor);
            if (hit.shape is not CircleShape)
            {
                currentThickness = hit.shape.Thickness;
                thicknessSlider.Value = currentThickness;
            }

            statusText.Text = $"Selected {hit.shape.GetType().Name.Replace("Shape", "")}. Drag to edit.";
            Redraw();
        }

        void ApplyDrag(int mx, int my)
        {
            int dx = mx - drag.MouseStartX;
            int dy = my - drag.MouseStartY;

            if (drag.Shape is LineShape line)
            {
                if (drag.Type == DragType.LineP1)
                {
                    line.X1 = drag.OrigX1 + dx;
                    line.Y1 = drag.OrigY1 + dy;
                }
                else if (drag.Type == DragType.LineP2)
                {
                    line.X2 = drag.OrigX2 + dx;
                    line.Y2 = drag.OrigY2 + dy;
                }
            }
            else if (drag.Shape is CircleShape circle)
            {
                if (drag.Type == DragType.CircleCenter)
                {
                    circle.CX = drag.OrigX1 + dx;
                    circle.CY = drag.OrigY1 + dy;
                }
                else if (drag.Type == DragType.CircleEdge)
                {
                    circle.R = Math.Max(1, (int)Math.Round(Dist(circle.CX, circle.CY, mx, my)));
                }
            }
            else if (drag.Shape is PolygonShape poly)
            {
                if (drag.Type == DragType.PolygonVertex)
                {
                    poly.Vertices[drag.Index][0] = drag.OrigVertices[drag.Index][0] + dx;
                    poly.Vertices[drag.Index][1] = drag.OrigVertices[drag.Index][1] + dy;
                }
                else if (drag.Type == DragType.PolygonEdge)
                {
                    int i1 = drag.Index, i2 = (i1 + 1) % poly.Vertices.Count;
                    poly.Vertices[i1][0] = drag.OrigVertices[i1][0] + dx;
                    poly.Vertices[i1][1] = drag.OrigVertices[i1][1] + dy;
                    poly.Vertices[i2][0] = drag.OrigVertices[i2][0] + dx;
                    poly.Vertices[i2][1] = drag.OrigVertices[i2][1] + dy;
                }
                else if (drag.Type == DragType.PolygonBody)
                {
                    for (int i = 0; i < poly.Vertices.Count; i++)
                    {
                        poly.Vertices[i][0] = drag.OrigVertices[i][0] + dx;
                        poly.Vertices[i][1] = drag.OrigVertices[i][1] + dy;
                    }
                }
            }
            else if (drag.Shape is RectangleShape rect)
            {
                if (drag.Type == DragType.RectCorner)
                {
                    switch (drag.Index)
                    {
                        case 0: rect.X1 = drag.OrigX1 + dx; rect.Y1 = drag.OrigY1 + dy; break;
                        case 1: rect.X1 = drag.OrigX1 + dx; rect.Y2 = drag.OrigY2 + dy; break;
                        case 2: rect.X2 = drag.OrigX2 + dx; rect.Y1 = drag.OrigY1 + dy; break;
                        case 3: rect.X2 = drag.OrigX2 + dx; rect.Y2 = drag.OrigY2 + dy; break;
                    }
                }
                else if (drag.Type == DragType.RectEdge)
                {
                    switch (drag.Index)
                    {
                        case 0:
                            if (drag.OrigY1 <= drag.OrigY2) rect.Y1 = drag.OrigY1 + dy;
                            else rect.Y2 = drag.OrigY2 + dy;
                            break;
                        case 1:
                            if (drag.OrigX1 >= drag.OrigX2) rect.X1 = drag.OrigX1 + dx;
                            else rect.X2 = drag.OrigX2 + dx;
                            break;
                        case 2:
                            if (drag.OrigY1 >= drag.OrigY2) rect.Y1 = drag.OrigY1 + dy;
                            else rect.Y2 = drag.OrigY2 + dy;
                            break;
                        case 3:
                            if (drag.OrigX1 <= drag.OrigX2) rect.X1 = drag.OrigX1 + dx;
                            else rect.X2 = drag.OrigX2 + dx;
                            break;
                    }
                }
                else if (drag.Type == DragType.RectBody)
                {
                    rect.X1 = drag.OrigX1 + dx; rect.Y1 = drag.OrigY1 + dy;
                    rect.X2 = drag.OrigX2 + dx; rect.Y2 = drag.OrigY2 + dy;
                }
            }
        }


        (Shape shape, DragType type, int index) HitTest(int x, int y)
        {
            for (int s = shapes.Count - 1; s >= 0; s--)
            {
                var shape = shapes[s];

                if (shape is LineShape line)
                {
                    if (Dist(x, y, line.X1, line.Y1) < HitRadius)
                        return (line, DragType.LineP1, 0);
                    if (Dist(x, y, line.X2, line.Y2) < HitRadius)
                        return (line, DragType.LineP2, 0);
                }
                else if (shape is CircleShape circle)
                {
                    double distCenter = Dist(x, y, circle.CX, circle.CY);
                    if (Dist(x, y, circle.CX + circle.R, circle.CY) < HitRadius)
                        return (circle, DragType.CircleEdge, 0);
                    if (distCenter < HitRadius)
                        return (circle, DragType.CircleCenter, 0);
                    if (Math.Abs(distCenter - circle.R) < HitRadius)
                        return (circle, DragType.CircleCenter, 0);
                }
                else if (shape is PolygonShape poly)
                {
                    for (int i = 0; i < poly.Vertices.Count; i++)
                        if (Dist(x, y, poly.Vertices[i][0], poly.Vertices[i][1]) < HitRadius)
                            return (poly, DragType.PolygonVertex, i);

                    for (int i = 0; i < poly.Vertices.Count; i++)
                    {
                        int ni = (i + 1) % poly.Vertices.Count;
                        if (DistToSegment(x, y, poly.Vertices[i][0], poly.Vertices[i][1], poly.Vertices[ni][0], poly.Vertices[ni][1]) < HitRadius)
                            return (poly, DragType.PolygonEdge, i);
                    }

                    if (IsInsidePolygon(x, y, poly.Vertices))
                        return (poly, DragType.PolygonBody, 0);
                }
                else if (shape is RectangleShape rect)
                {
                    int[][] corners = {
                        new[] { rect.X1, rect.Y1 },
                        new[] { rect.X1, rect.Y2 },
                        new[] { rect.X2, rect.Y1 },
                        new[] { rect.X2, rect.Y2 }
                    };
                    for (int i = 0; i < 4; i++)
                        if (Dist(x, y, corners[i][0], corners[i][1]) < HitRadius)
                            return (rect, DragType.RectCorner, i);

                    int l = rect.Left, t = rect.Top, r = rect.Right, b = rect.Bottom;
                    if (DistToSegment(x, y, l, t, r, t) < HitRadius) return (rect, DragType.RectEdge, 0);
                    if (DistToSegment(x, y, r, t, r, b) < HitRadius) return (rect, DragType.RectEdge, 1);
                    if (DistToSegment(x, y, r, b, l, b) < HitRadius) return (rect, DragType.RectEdge, 2);
                    if (DistToSegment(x, y, l, b, l, t) < HitRadius) return (rect, DragType.RectEdge, 3);

                    if (x >= l && x <= r && y >= t && y <= b)
                        return (rect, DragType.RectBody, 0);
                }
            }

            return (null, DragType.None, 0);
        }

        private void Tool_Click(object sender, RoutedEventArgs e)
        {
            CancelDrawing();
            CancelClipWorkflow();
            if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string tag)
            {
                currentTool = Enum.Parse<Tool>(tag);
                statusText.Text = currentTool switch
                {
                    Tool.Select => "Select mode.",
                    Tool.DrawLine => "Line tool. Click start point.",
                    Tool.DrawCircle => "Circle tool. Click center.",
                    Tool.DrawPolygon => "Polygon tool. Click to add vertices.",
                    Tool.DrawRectangle => "Rectangle tool. Click first corner.",
                    _ => "Ready."
                };
            }
            Redraw();
        }

        private void DeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape != null)
            {
                clipRelations.RemoveAll(cr => cr.poly == selectedShape || cr.rect == selectedShape);
                shapes.Remove(selectedShape);
                selectedShape = null;
                statusText.Text = "Shape deleted.";
                Redraw();
            }
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            shapes.Clear();
            clipRelations.Clear();
            selectedShape = null;
            CancelDrawing();
            CancelClipWorkflow();
            statusText.Text = "All shapes cleared.";
            Redraw();
        }

        private void ColorPreview_Click(object sender, MouseButtonEventArgs e)
        {
            var dlg = new System.Windows.Forms.ColorDialog
            {
                Color = System.Drawing.Color.FromArgb(currentColor.R, currentColor.G, currentColor.B),
                FullOpen = true
            };

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                currentColor = Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B);
                colorPreview.Background = new SolidColorBrush(currentColor);

                if (selectedShape != null)
                {
                    selectedShape.SetColor(currentColor);
                    Redraw();
                }
            }
        }

        private void Thickness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int val = (int)e.NewValue;
            if (val % 2 == 0) val++;
            currentThickness = val;

            if (thicknessLabel != null)
                thicknessLabel.Content = val.ToString();

            if (selectedShape != null && selectedShape is not CircleShape)
            {
                selectedShape.Thickness = val;
                Redraw();
            }
        }

        private void AntiAlias_Click(object sender, RoutedEventArgs e)
        {
            antiAliasing = cbAntiAlias.IsChecked == true;
            statusText.Text = antiAliasing
                ? "Anti-aliasing ON (Xiaolin Wu). Thickness ignored."
                : "Anti-aliasing OFF.";
            Redraw();
        }

        private void FillColor_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape is not PolygonShape poly)
                return;

            var dlg = new System.Windows.Forms.ColorDialog { FullOpen = true };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                Color fc = Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B);
                poly.FillColorHex = $"#{fc.R:X2}{fc.G:X2}{fc.B:X2}";
                poly.FillImagePixels = null;
                poly.FillImageFile = null;
                poly.FillImageRawBytes = null;
                poly.FillImageWidth = 0;
                poly.FillImageHeight = 0;
                statusText.Text = "Fill color applied.";
                Redraw();
            }
        }

        private void FillImage_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape is not PolygonShape poly)
                return;

            var dlg = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All|*.*" };
            if (dlg.ShowDialog() != true)
                return;

            try
            {
                poly.FillImageRawBytes = File.ReadAllBytes(dlg.FileName);
                poly.FillImageFile = Path.GetFileName(dlg.FileName);
                DecodeImagePixels(poly);
                poly.FillColorHex = null;
                statusText.Text = $"Image fill loaded: {poly.FillImageFile}";
                Redraw();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load image: {ex.Message}");
            }
        }

        private void ClearFill_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape is not PolygonShape poly)
                return;
            poly.FillColorHex = null;
            poly.FillImageFile = null;
            poly.FillImageRawBytes = null;
            poly.FillImagePixels = null;
            poly.FillImageWidth = 0;
            poly.FillImageHeight = 0;
            statusText.Text = "Fill cleared.";
            Redraw();
        }

        // Decodes raw image bytes into BGRA pixel array for the scanline fill
        void DecodeImagePixels(PolygonShape poly)
        {
            if (poly.FillImageRawBytes == null || poly.FillImageRawBytes.Length == 0)
            {
                poly.FillImagePixels = null;
                return;
            }

            try
            {
                using var ms = new MemoryStream(poly.FillImageRawBytes);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource = ms;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();

                var converted = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
                int w = converted.PixelWidth, h = converted.PixelHeight;
                byte[] pixels = new byte[h * w * 4];
                converted.CopyPixels(pixels, w * 4, 0);

                poly.FillImagePixels = pixels;
                poly.FillImageWidth = w;
                poly.FillImageHeight = h;
            }
            catch
            {
                poly.FillImagePixels = null;
            }
        }

        void UpdateButtonStates()
        {
            if (btnClipPolygon == null)
                return;

            bool hasPolygon = shapes.Any(s => s is PolygonShape);
            bool hasRectangle = shapes.Any(s => s is RectangleShape);
            bool polySelected = selectedShape is PolygonShape;

            btnClipPolygon.IsEnabled = hasPolygon && hasRectangle;

            bool hasClip = false;
            if (selectedShape is PolygonShape sp)
                hasClip = clipRelations.Any(cr => cr.poly == sp);
            else if (selectedShape is RectangleShape sr)
                hasClip = clipRelations.Any(cr => cr.rect == sr);
            btnRemoveClip.IsEnabled = hasClip;

            btnFillColor.IsEnabled = polySelected;
            btnFillImage.IsEnabled = polySelected;
            btnClearFill.IsEnabled = polySelected && ((PolygonShape)selectedShape).HasFill;
        }

        private void ClipPolygon_Click(object sender, RoutedEventArgs e)
        {
            CancelClipWorkflow();
            clipPickingPolygon = true;
            statusText.Text = "CLIP: Click a polygon to clip.";
        }

        private void RemoveClip_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape is PolygonShape poly)
            {
                int removed = clipRelations.RemoveAll(cr => cr.poly == poly);
                statusText.Text = removed > 0 ? "Clip removed." : "No clip on this polygon.";
            }
            else if (selectedShape is RectangleShape rect)
            {
                int removed = clipRelations.RemoveAll(cr => cr.rect == rect);
                statusText.Text = removed > 0 ? "Clip(s) removed." : "No clip on this rectangle.";
            }
            Redraw();
        }

        void HandleClipClick(int x, int y)
        {
            var hit = HitTest(x, y);

            if (clipPickingPolygon)
            {
                if (hit.shape is PolygonShape poly)
                {
                    clipPendingPoly = poly;
                    clipPickingPolygon = false;
                    clipPickingRect = true;
                    selectedShape = poly;
                    statusText.Text = "CLIP: Now click a rectangle.";
                    Redraw();
                }
                else
                    statusText.Text = "CLIP: Click on a polygon. (Right-click to cancel)";
            }
            else if (clipPickingRect)
            {
                if (hit.shape is RectangleShape rect)
                {
                    clipRelations.RemoveAll(cr => cr.poly == clipPendingPoly);
                    clipRelations.Add((clipPendingPoly, rect));
                    CancelClipWorkflow();
                    statusText.Text = "Clip applied.";
                    Redraw();
                }
                else
                    statusText.Text = "CLIP: Click on a rectangle. (Right-click to cancel)";
            }
        }

        void CancelClipWorkflow()
        {
            clipPickingPolygon = false;
            clipPickingRect = false;
            clipPendingPoly = null;
        }


        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "JSON|*.json",
                DefaultExt = ".json",
                FileName = "shapes"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string saveDir = Path.GetDirectoryName(dlg.FileName);
                string baseName = Path.GetFileNameWithoutExtension(dlg.FileName);

                var file = new SaveFile();
                foreach (var s in shapes)
                {
                    if (s is LineShape l) file.Lines.Add(l);
                    else if (s is CircleShape c) file.Circles.Add(c);
                    else if (s is PolygonShape p) file.Polygons.Add(p);
                    else if (s is RectangleShape r) file.Rectangles.Add(r);
                }

                for (int i = 0; i < file.Polygons.Count; i++)
                {
                    var poly = file.Polygons[i];
                    if (poly.FillImageRawBytes != null && poly.FillImageRawBytes.Length > 0)
                    {
                        string ext = Path.GetExtension(poly.FillImageFile ?? ".png");
                        string imgName = $"{baseName}_fill_{i}{ext}";
                        System.IO.File.WriteAllBytes(Path.Combine(saveDir, imgName), poly.FillImageRawBytes);
                        poly.FillImageFile = imgName;
                    }
                }

                foreach (var (poly, rect) in clipRelations)
                {
                    int pi = file.Polygons.IndexOf(poly);
                    int ri = file.Rectangles.IndexOf(rect);
                    if (pi >= 0 && ri >= 0)
                        file.ClipRelations.Add(new ClipRelation { PolygonIndex = pi, RectangleIndex = ri });
                }

                string json = JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(dlg.FileName, json);
                statusText.Text = $"Saved {shapes.Count} shapes.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Save failed: {ex.Message}");
            }
        }

        private void Load_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string loadDir = Path.GetDirectoryName(dlg.FileName);
                var file = JsonSerializer.Deserialize<SaveFile>(System.IO.File.ReadAllText(dlg.FileName));

                shapes.Clear();
                clipRelations.Clear();
                selectedShape = null;
                CancelDrawing();
                CancelClipWorkflow();

                if (file.Lines != null) shapes.AddRange(file.Lines);
                if (file.Circles != null) shapes.AddRange(file.Circles);
                if (file.Polygons != null)
                {
                    foreach (var poly in file.Polygons)
                    {
                        if (!string.IsNullOrEmpty(poly.FillImageFile))
                        {
                            string imgPath = Path.Combine(loadDir, poly.FillImageFile);
                            if (System.IO.File.Exists(imgPath))
                            {
                                poly.FillImageRawBytes = System.IO.File.ReadAllBytes(imgPath);
                                DecodeImagePixels(poly);
                            }
                        }
                    }
                    shapes.AddRange(file.Polygons);
                }
                if (file.Rectangles != null) shapes.AddRange(file.Rectangles);

                if (file.ClipRelations != null && file.Polygons != null && file.Rectangles != null)
                {
                    foreach (var cr in file.ClipRelations)
                    {
                        if (cr.PolygonIndex < file.Polygons.Count && cr.RectangleIndex < file.Rectangles.Count)
                            clipRelations.Add((file.Polygons[cr.PolygonIndex], file.Rectangles[cr.RectangleIndex]));
                    }
                }

                statusText.Text = $"Loaded {shapes.Count} shapes.";
                Redraw();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Load failed: {ex.Message}");
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && selectedShape != null)
            {
                clipRelations.RemoveAll(cr => cr.poly == selectedShape || cr.rect == selectedShape);
                shapes.Remove(selectedShape);
                selectedShape = null;
                statusText.Text = "Shape deleted.";
                Redraw();
            }
            else if (e.Key == Key.Escape)
            {
                CancelDrawing();
                CancelClipWorkflow();
                selectedShape = null;
                Redraw();
            }
        }

        void CancelDrawing()
        {
            waitingSecondClick = false;
            buildingPolygon = false;
            polyPoints.Clear();
            Redraw();
        }

        static double Dist(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        static double DistToSegment(double px, double py, double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double len2 = dx * dx + dy * dy;
            if (len2 < 0.001) return Dist(px, py, x1, y1);

            double t = Math.Clamp(((px - x1) * dx + (py - y1) * dy) / len2, 0, 1);
            return Dist(px, py, x1 + t * dx, y1 + t * dy);
        }

        static bool IsInsidePolygon(double px, double py, List<int[]> verts)
        {
            bool inside = false;
            int n = verts.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = verts[i][0], yi = verts[i][1];
                double xj = verts[j][0], yj = verts[j][1];
                if (((yi > py) != (yj > py)) && (px < (xj - xi) * (py - yi) / (yj - yi) + xi))
                    inside = !inside;
            }
            return inside;
        }
    }
}