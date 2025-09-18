using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.IO;
using System.ComponentModel;
using System.Windows.Threading;
using System.Linq;
using System.Windows.Media;

namespace PhotosScreensaver
{
    /// <summary>
    /// Interaction logic for PhotoScreenSaver
    /// </summary>
    public partial class PhotoScreensaver : Window, IDisposable, INotifyPropertyChanged
    {
        private List<string> ImageFiles = new List<string>();
        private List<FallingImage> FallingImages = new List<FallingImage>();
        private Queue<string> ImageQueue = new Queue<string>();
        private Random RandomGenerator;
        private bool IsMouseActive;
        private Point MousePosition;
        private bool Disposed;
        private string CurrentImageSrc = string.Empty;
        private string CurrentTime = string.Empty;

        // Animation and timing
        private DispatcherTimer AnimationTimer;
        private Timer ImageSpawnTimer;
        private DateTime LastFrameTime;
        
        // Settings
        private double ImageDensity = 3.0;
        private double FlowSpeed = 50.0;
        private int Direction = 0; // 0 = down, 1 = up, 2 = left, 3 = right
        private Color BackgroundColor1 = Color.FromRgb(26, 26, 46);
        private Color BackgroundColor2 = Color.FromRgb(22, 33, 62);
        private bool ShowClock = false;
        private double PerformanceScale = 1.0;
        private int MaxVisibleImages = 20;

        public event PropertyChangedEventHandler PropertyChanged;

        public string ImageSrc
        {
            get 
            {
                return this.CurrentImageSrc; 
            }
            set
            {
                this.CurrentImageSrc = value;
                OnPropertyChanged("ImageSrc");
            }
        }

        public string CurrentTimeProperty
        {
            get 
            {
                return this.CurrentTime; 
            }
            set
            {
                this.CurrentTime = value;
                OnPropertyChanged("CurrentTime");
            }
        }

        public PhotoScreensaver(List<string> imageFiles, int windowIndex)
        {
            // This is required to get the binding hooked up to the XAML
            DataContext = this;

            InitializeComponent();

            ImageFiles = imageFiles;
            RandomGenerator = new Random(windowIndex * (DateTime.Now.Hour * 1000000 + DateTime.Now.Minute * 10000 + DateTime.Now.Millisecond));

            LoadSettings();
            SetupImageQueue();
            InitializeAnimation();
            UpdateBackgroundGradient();
            UpdateClockVisibility();

            LastFrameTime = DateTime.Now;
        }

        private void LoadSettings()
        {
            // Load existing settings
            var delay = SettingsUtilities.LoadSetting("delay");
            if (delay != null && double.TryParse(delay.ToString(), out double delayValue))
            {
                FlowSpeed = Math.Max(10, delayValue * 10); // Convert delay to speed
            }

            // Load new settings with defaults
            var density = SettingsUtilities.LoadSetting("density");
            if (density != null && double.TryParse(density.ToString(), out double densityValue))
            {
                ImageDensity = Math.Max(0.5, Math.Min(10, densityValue));
            }

            var flowSpeed = SettingsUtilities.LoadSetting("flowspeed");
            if (flowSpeed != null && double.TryParse(flowSpeed.ToString(), out double speedValue))
            {
                FlowSpeed = Math.Max(10, Math.Min(200, speedValue));
            }

            var direction = SettingsUtilities.LoadSetting("direction");
            if (direction != null && int.TryParse(direction.ToString(), out int dirValue))
            {
                Direction = Math.Max(0, Math.Min(3, dirValue));
            }

            var bgColor1 = SettingsUtilities.LoadSetting("bgcolor1");
            if (bgColor1 != null && bgColor1.ToString().StartsWith("#"))
            {
                try
                {
                    BackgroundColor1 = (Color)ColorConverter.ConvertFromString(bgColor1.ToString());
                }
                catch { }
            }

            var bgColor2 = SettingsUtilities.LoadSetting("bgcolor2");
            if (bgColor2 != null && bgColor2.ToString().StartsWith("#"))
            {
                try
                {
                    BackgroundColor2 = (Color)ColorConverter.ConvertFromString(bgColor2.ToString());
                }
                catch { }
            }

            var showClock = SettingsUtilities.LoadSetting("showclock");
            if (showClock != null && bool.TryParse(showClock.ToString(), out bool clockValue))
            {
                ShowClock = clockValue;
            }

            var perfScale = SettingsUtilities.LoadSetting("performancescale");
            if (perfScale != null && double.TryParse(perfScale.ToString(), out double scaleValue))
            {
                PerformanceScale = Math.Max(0.1, Math.Min(2.0, scaleValue));
            }
        }

        private void SetupImageQueue()
        {
            // Shuffle images and add to queue
            var shuffledImages = ImageFiles.OrderBy(x => RandomGenerator.Next()).ToList();
            foreach (var image in shuffledImages)
            {
                ImageQueue.Enqueue(image);
            }
        }

        private void InitializeAnimation()
        {
            // Animation timer for smooth movement
            AnimationTimer = new DispatcherTimer();
            AnimationTimer.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            AnimationTimer.Tick += AnimationTimer_Tick;
            AnimationTimer.Start();

            // Timer for spawning new images
            var spawnInterval = (int)(1000 / ImageDensity); // Images per second
            ImageSpawnTimer = new Timer(SpawnNewImage, null, 0, spawnInterval);
        }

        private void UpdateBackgroundGradient()
        {
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(0, 1);
            brush.GradientStops.Add(new GradientStop(BackgroundColor1, 0));
            brush.GradientStops.Add(new GradientStop(BackgroundColor2, 1));
            BackgroundGrid.Background = brush;
        }

        private void UpdateClockVisibility()
        {
            DigitalClock.Visibility = ShowClock ? Visibility.Visible : Visibility.Collapsed;
        }

        void OnLoaded(object sender, EventArgs e)
        {

#if !DEBUG
            Topmost = true;
            MouseMove += new MouseEventHandler(PhotoStack_MouseMove);
            MouseDown += new MouseButtonEventHandler(PhotoStack_MouseDown);
            KeyDown += new KeyEventHandler(PhotoStack_KeyDown);
#endif
        }

        void PhotoStack_KeyDown(object sender, KeyEventArgs e)
        {
            Application.Current.Shutdown();
        }

        void PhotoStack_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Application.Current.Shutdown();
        }

        void PhotoStack_MouseMove(object sender, MouseEventArgs e)
        {
            Point currentPosition = e.MouseDevice.GetPosition(this);
            // Set IsActive and MouseLocation only the first time this event is called.
            if (!IsMouseActive)
            {
                MousePosition = currentPosition;
                IsMouseActive = true;
            }
            else
            {
                // If the mouse has moved significantly since first call, close.
                if ((Math.Abs(MousePosition.X - currentPosition.X) > 10) ||
                    (Math.Abs(MousePosition.Y - currentPosition.Y) > 10))
                {
                    Application.Current.Shutdown();
                }
            }
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            var currentTime = DateTime.Now;
            var deltaTime = (currentTime - LastFrameTime).TotalSeconds;
            LastFrameTime = currentTime;

            // Update clock if visible
            if (ShowClock)
            {
                CurrentTimeProperty = currentTime.ToString("HH:mm:ss");
            }

            // Update all falling images
            for (int i = FallingImages.Count - 1; i >= 0; i--)
            {
                var image = FallingImages[i];
                
                // Update position based on direction
                switch (Direction)
                {
                    case 0: // Down
                        image.Y += image.Speed * deltaTime;
                        break;
                    case 1: // Up
                        image.Y -= image.Speed * deltaTime;
                        break;
                    case 2: // Left
                        image.X -= image.Speed * deltaTime;
                        break;
                    case 3: // Right
                        image.X += image.Speed * deltaTime;
                        break;
                }

                // Check if image should be visible
                if (image.ShouldBeVisible() && !image.IsVisible)
                {
                    image.LoadImage();
                    if (image.IsLoaded)
                    {
                        FallingImagesCanvas.Children.Add(image.ImageElement);
                        image.IsVisible = true;
                    }
                }

                // Update canvas position if visible
                if (image.IsVisible)
                {
                    image.SetCanvasPosition();
                }

                // Remove off-screen images
                if (IsImageOffScreen(image))
                {
                    if (image.IsVisible)
                    {
                        FallingImagesCanvas.Children.Remove(image.ImageElement);
                    }
                    image.UnloadImage();
                    FallingImages.RemoveAt(i);
                }
            }

            // Limit number of visible images for performance
            while (FallingImages.Count(i => i.IsVisible) > MaxVisibleImages)
            {
                var oldestVisible = FallingImages.FirstOrDefault(i => i.IsVisible);
                if (oldestVisible != null)
                {
                    FallingImagesCanvas.Children.Remove(oldestVisible.ImageElement);
                    oldestVisible.UnloadImage();
                    FallingImages.Remove(oldestVisible);
                }
            }
        }

        private void SpawnNewImage(object state)
        {
            this.Dispatcher.Invoke(() =>
            {
                if (FallingImages.Count < MaxVisibleImages * 2) // Allow some off-screen images
                {
                    if (ImageQueue.Count == 0)
                    {
                        // Refill queue for looping
                        SetupImageQueue();
                    }

                    if (ImageQueue.Count > 0)
                    {
                        var imagePath = ImageQueue.Dequeue();
                        var newImage = new FallingImage(imagePath, ActualWidth, ActualHeight, RandomGenerator, FlowSpeed, PerformanceScale);
                        
                        // Position based on direction
                        switch (Direction)
                        {
                            case 0: // Down - start above screen
                                newImage.Y = -newImage.Height - RandomGenerator.Next(0, 200);
                                break;
                            case 1: // Up - start below screen
                                newImage.Y = ActualHeight + RandomGenerator.Next(0, 200);
                                break;
                            case 2: // Left - start right of screen
                                newImage.X = ActualWidth + RandomGenerator.Next(0, 200);
                                newImage.Y = RandomGenerator.NextDouble() * ActualHeight;
                                break;
                            case 3: // Right - start left of screen
                                newImage.X = -newImage.Width - RandomGenerator.Next(0, 200);
                                newImage.Y = RandomGenerator.NextDouble() * ActualHeight;
                                break;
                        }

                        FallingImages.Add(newImage);
                    }
                }
            });
        }

        private bool IsImageOffScreen(FallingImage image)
        {
            switch (Direction)
            {
                case 0: // Down
                    return image.Y > ActualHeight + image.Height;
                case 1: // Up
                    return image.Y + image.Height < -image.Height;
                case 2: // Left
                    return image.X + image.Width < -image.Width;
                case 3: // Right
                    return image.X > ActualWidth + image.Width;
                default:
                    return false;
            }
        }


        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        // Protected implementation of Dispose pattern.
        protected virtual void Dispose(bool disposing)
        {
            if (Disposed)
                return;

            if (disposing)
            {
                AnimationTimer?.Stop();
                ImageSpawnTimer?.Dispose();
                
                // Clean up all falling images
                foreach (var image in FallingImages)
                {
                    if (image.IsVisible)
                    {
                        FallingImagesCanvas.Children.Remove(image.ImageElement);
                    }
                    image.UnloadImage();
                }
                FallingImages.Clear();
            }

            Disposed = true;
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}