# WPF Raster Graphics Editor

A drawing application where all rendering is done pixel-by-pixel using classic rasterization algorithms. Part of the "Computer Graphics 1" course at Warsaw University of Technology.

## Implemented algorithms

- **Symmetric Midpoint** line drawing
- **Midpoint** circle algorithm
- **Xiaolin Wu** anti-aliased line drawing
- **Scan-Line polygon fill** (Edge Table based) with solid color and image texture fill
- **Liang-Barsky** line clipping against a rectangular region
- **Brush thick line** rendering

## Features

- Draw lines, circles, polygons, and rectangles on a pixel canvas
- Select, drag, and edit individual vertices of any shape
- Configurable line color and thickness
- Polygon fill with solid color or image texture
- Save/load scenes as JSON

## Tech

C#, WPF, XAML, .NET 8
