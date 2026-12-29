using ChecklistTracker.Config;
using ChecklistTracker.CoreUtils;
using ChecklistTracker.Layout.GossipNotebook;
using ChecklistTracker.LogicProvider;
using ChecklistTracker.ViewModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SharpHook;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Contracts;
using System.Reflection;
using System.Runtime.InteropServices;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace ChecklistTracker
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        private readonly List<MainWindow> SecondaryWindows = [];

        private readonly Lazy<TrackerConfig> Config;

        private readonly Lazy<ScreenCaptureManager> ScreenCaptureManager;

        public static readonly Lazy<TaskPoolGlobalHook> GlobalHooks = new(() =>
        {
            var hooks = new TaskPoolGlobalHook();
            hooks.RunAsync();
            return hooks;
        });

        private static MainWindow? MainWindow;

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();
            this.UnhandledException += App_UnhandledException;

            Config = new Lazy<TrackerConfig>(() => TrackerConfig.Init().Result);
            ScreenCaptureManager = new Lazy<ScreenCaptureManager>(() => new ScreenCaptureManager(Config.Value.UserConfig));
        }

        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        /// <param name="args">Details about the launch request and process.</param>
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {

            var config = TrackerConfig.Init().Result;

            var logicEngine = config.UserConfig.ShowLocationTracker ? new LogicEngine(config, "v8.0") : null;

            var inventory = new Inventory(logicEngine);

            CheckListViewModel.GlobalInstance = new CheckListViewModel(
                config,
                inventory,
                logicEngine);

            MainWindow = new MainWindow(config, ScreenCaptureManager.Value);
            MainWindow.Activate();
            MainWindow.AppWindow.Closing += (o, e) => GlobalHooks.Value.Stop();

            LayoutTracker();

            CheckListViewModel.GlobalInstance.Config.UserConfig.OnPropertyChanged(
                nameof(UserConfig.LayoutPath),
                (o, args) => MainWindow.DispatcherQueue.TryEnqueue(DispatchLayoutChange));
        }

        private void LayoutTracker()
        {
            SecondaryWindows.ForEach(w => w.Close());
            SecondaryWindows.Clear();

            Contract.Assert(MainWindow != null);
            Contract.Assert(CheckListViewModel.GlobalInstance != null);

            var layoutDoc = ResourceFinder.ReadResourceFile(CheckListViewModel.GlobalInstance.Config.UserConfig.LayoutPath).Result;
            var layout = GossipNotebookLayout.ParseLayout(layoutDoc);

            var window = layout.Windows[0];

            MainWindow.LayoutDesign(window, layout.Style);

            foreach (var item in layout.Windows.Skip(1))
            {
                var otherWindow = new MainWindow(CheckListViewModel.GlobalInstance.Config, ScreenCaptureManager.Value);
                otherWindow.LayoutDesign(item, layout.Style);
                otherWindow.Activate();
                SecondaryWindows.Add(otherWindow);
            }

            MainWindow.Activate();

            if (layout.TrackerConfig.EnableLogic)
            {
                CheckPage.Launch();
            }
        }

        private void DispatchLayoutChange()
        {
            LayoutTracker();
        }


        private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            Logging.WriteLine("Exception caught " + e.Exception);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetForegroundWindow(IntPtr hwnd);

        public static void SetWindowFocus(Window window)
        {
            var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            SetForegroundWindow(hWnd);
        }
        public static void SetWindowFocus()
        {
            if (MainWindow == null)
            {
                return;
            }
            SetWindowFocus(MainWindow);
        }
    }
}
