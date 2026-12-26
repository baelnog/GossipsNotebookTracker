using ChecklistTracker.Config;
using ChecklistTracker.CoreUtils;
using ChecklistTracker.Images;
using HPPH;
using ScreenCapture.NET;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using Windows.Foundation.Diagnostics;
using Windows.Graphics.Imaging;

namespace ChecklistTracker.ViewModel
{
    public partial class ScreenCaptureManager : INotifyPropertyChanged
    {
#pragma warning disable 67
        public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore 67

        public ObservableCollection<Display> AvailableDisplays { get; private set; }

        private Dictionary<string, Task<IScreenCapture>> _ScreenCaptures = new ();
        private ConcurrentDictionary<(IScreenCapture, Rectangle), ICaptureZone> _CaptureZones = new();

        private readonly Lazy<IScreenCaptureService> ScreenCaptureService = new Lazy<IScreenCaptureService>(InitCaptureService);
            
        private readonly UserConfig UserConfig;

        public string SelectedScreenId { get; set; }

        public string ScreenShotDisplayString { get; set; }

        private static IScreenCaptureService InitCaptureService()
        {
            if (WGCScreenCaptureService.IsSupported())
            {
                return new WGCScreenCaptureService();
            }
            return new DX11ScreenCaptureService();
        }

        public ScreenCaptureManager(UserConfig userConfig)
        {
            this.UserConfig = userConfig;
            // Get all available graphics cards
            IEnumerable<GraphicsCard> graphicsCards = ScreenCaptureService.Value.GetGraphicsCards();
            var graphicsCard = graphicsCards.FirstOrDefault();
            // Get the displays from the graphics card(s) you are interested in
            var displays = ScreenCaptureService.Value.GetDisplays(graphicsCard).ToList();
            AvailableDisplays = new ObservableCollection<Display>(displays);

            string? selectedDisplayId = null;
            foreach (var display in displays)
            {
                _ScreenCaptures.Add(display.Id, InitializeScreenCapture(display));
                if (DisplayHardwareMapper.TryGetHardwareId(display.DeviceName, out var hardwareId))
                {
                    if (hardwareId == userConfig.ScreenShotScreen)
                    {
                        selectedDisplayId = display.Id;
                    }
                }
            }

            if (selectedDisplayId == null)
            {
                selectedDisplayId = _ScreenCaptures.First().Key;
            }
            SelectedScreenId = selectedDisplayId!;

            var selectedDisplay = AvailableDisplays.Where(disp => disp.Id == SelectedScreenId).First();
            DisplayHardwareMapper.TryGetDeviceString(selectedDisplay.DeviceName, out var displayString);
            ScreenShotDisplayString = displayString ?? selectedDisplay.DeviceName;

            PropertyChanged += ScreenCaptureManager_PropertyChanged;
        }

        private void ScreenCaptureManager_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SelectedScreenId))
            {
                var selectedDevice = AvailableDisplays
                    .Where(d => d.Id == SelectedScreenId)
                    .FirstOrDefault();

                if (DisplayHardwareMapper.TryGetHardwareId(selectedDevice.DeviceName, out var deviceId))
                {
                    UserConfig.ScreenShotScreen = deviceId!;
                    DisplayHardwareMapper.TryGetDeviceString(selectedDevice.DeviceName, out var displayString);
                    ScreenShotDisplayString = displayString ?? selectedDevice.DeviceName;
                }
            }
        }

        private async Task<IScreenCapture> InitializeScreenCapture(Display display)
        {
            return await Task.Run(() => ScreenCaptureService.Value.GetScreenCapture(display));
        }

        private SoftwareBitmap? DoCaptureZone(ICaptureZone captureZone)
        {
            using (var frame = captureZone.AcquireFrame())
            {
                return frame.CopyImage().ToSoftwareBitmap();
            }

        }

        private bool DoCaptureScreen(IScreenCapture screen, bool isRetry = false)
        {
            var result = screen.CaptureScreen();
            switch(result)
            {
                case CaptureResult.NewFrame:
                    return true;
                case CaptureResult.Restarting:
                    Logging.WriteLine($"Didn't capture screenshot with {result}, retrying: {!isRetry}.");
                    return isRetry ? false : DoCaptureScreen(screen, isRetry: true);
                case CaptureResult.Failed:
                case CaptureResult.Unavailable:
                    Logging.WriteLine($"Didn't capture screenshot with {result}.", screen.LastError!);
                    return false;
                default:
                    Logging.WriteLine($"Didn't capture screenshot with {result}.");
                    return false;
            }
        }

        public async Task<SoftwareBitmap?> DoCapture(Rectangle clipRegion)
        {
            var screen = await _ScreenCaptures[SelectedScreenId];
            var captureZone = _CaptureZones.GetOrAdd((screen, clipRegion), (key) => RegisterCaptureZone(key.Item1, key.Item2));

            if (!DoCaptureScreen(screen))
            {
                return null;
            }

            var bitmap = DoCaptureZone(captureZone);
            if (bitmap == null)
            {
                Logging.WriteLine("Capture failed, retrying...");
                bitmap = DoCaptureZone(captureZone);
            }

            if (bitmap == null)
            {
                Logging.WriteLine("Capture failed again. Giving up...");
            }
            return bitmap;
        }

        private ICaptureZone RegisterCaptureZone(IScreenCapture screen, Rectangle clipRegion)
        {
            var x = (int)(clipRegion.X * screen.Display.Width / 100.0);
            var y = (int)(clipRegion.Y * screen.Display.Height / 100.0);
            var width = (int)(clipRegion.Width * screen.Display.Width / 100.0);
            var height = (int)(clipRegion.Height * screen.Display.Height / 100.0);

            // Register the regions you want to capture on the screen
            // Capture the whole screen
            return screen.RegisterCaptureZone(new CaptureRegion(x, y, width, height));
        }

    }
}
