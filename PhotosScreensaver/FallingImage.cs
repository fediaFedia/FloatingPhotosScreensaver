using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace PhotosScreensaver
{
    public class FallingImage
    {
        public Image ImageElement { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Speed { get; set; }
        public string FilePath { get; set; }
        public bool IsLoaded { get; set; }
        public bool IsVisible { get; set; }
        public double ScreenHeight { get; set; }
        public double ScreenWidth { get; set; }

        public FallingImage(string filePath, double screenWidth, double screenHeight, Random random, double baseSpeed, double scaleMultiplier)
        {
            FilePath = filePath;
            ScreenWidth = screenWidth;
            ScreenHeight = screenHeight;
            
            // Random size between 80 and 300 pixels, affected by scale multiplier
            var baseSize = random.Next(80, 301);
            Width = baseSize * scaleMultiplier;
            Height = baseSize * scaleMultiplier;
            
            // Parallax effect: bigger images move faster
            var sizeRatio = baseSize / 300.0; // normalized 0-1
            Speed = baseSpeed * (0.5 + sizeRatio); // slower images move 0.5x, faster move 1.5x base speed
            
            // Random horizontal position
            X = random.NextDouble() * (screenWidth + Width) - Width;
            
            // Start above screen
            Y = -Height - random.Next(0, 200);
            
            IsLoaded = false;
            IsVisible = false;
            
            CreateImageElement();
        }

        private void CreateImageElement()
        {
            ImageElement = new Image
            {
                Width = Width,
                Height = Height,
                Stretch = Stretch.UniformToFill,
                Opacity = 0.85
            };
            
            // Add subtle shadow effect
            ImageElement.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                ShadowDepth = 3,
                BlurRadius = 5,
                Color = Colors.Black,
                Opacity = 0.3
            };
        }

        public void LoadImage()
        {
            if (!IsLoaded)
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(FilePath);
                    bitmap.DecodePixelWidth = (int)Width; // Decode at display size for performance
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    
                    ImageElement.Source = bitmap;
                    IsLoaded = true;
                }
                catch (Exception)
                {
                    // Skip problematic images
                    IsLoaded = false;
                }
            }
        }

        public void UnloadImage()
        {
            if (IsLoaded)
            {
                ImageElement.Source = null;
                IsLoaded = false;
            }
        }

        public void UpdatePosition(double deltaTime)
        {
            Y += Speed * deltaTime;
        }

        public bool IsOffScreen()
        {
            return Y > ScreenHeight + Height;
        }

        public bool ShouldBeVisible()
        {
            return Y + Height > -100; // Start loading a bit before visible
        }

        public void SetCanvasPosition()
        {
            Canvas.SetLeft(ImageElement, X);
            Canvas.SetTop(ImageElement, Y);
        }
    }
}
