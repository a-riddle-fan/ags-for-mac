using System.Collections.Generic;
using System.Linq;
using Avalonia.Input.Platform;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using AGS.Editor.Avalonia.ViewModels;

namespace AGS.Editor.Avalonia.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            InstallDragDrop();
            Closing += (s, e) => SaveDockLayout();
            // scripts changed outside the editor are offered for reloading when the window becomes active
            Activated += (s, e) => (DataContext as MainWindowViewModel)?.OnMainWindowActivated();
            Deactivated += (s, e) => { if (DataContext is MainWindowViewModel vm) vm.IsWindowActive = false; };
        }

        protected override void OnDataContextChanged(System.EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (DataContext is MainWindowViewModel vm)
            {
                Tag = vm; // templates reach the view model through $parent[Window].Tag (also in floating windows)
                SetUpDock(vm);
                vm.ResetLayout = ResetDockLayout;
                vm.PickProjectFile = PickProjectFileAsync;
                vm.PickSaveFile = PickSaveFileAsync;
                vm.PickOpenFiles = PickOpenFilesAsync;
                vm.PickFolder = PickFolderAsync;
                vm.CopyImageToClipboard = CopyImageToClipboardAsync;
                vm.GetClipboardImage = GetClipboardImageAsync;
                vm.BringToFront = () => { Activate(); Topmost = true; Topmost = false; };
                vm.RecentProjectsChanged += () => RebuildOpenRecentMenu(vm);
                RebuildOpenRecentMenu(vm);
            }
        }

        /// <summary>File → Open Recent: one item per remembered project (native menus have no item templates).</summary>
        private void RebuildOpenRecentMenu(MainWindowViewModel vm)
        {
            // NativeMenuItems are no controls, so x:Name gives no field: find the item in the menu bar by its header
            NativeMenuItem openRecent = NativeMenu.GetMenu(this)?.Items.OfType<NativeMenuItem>()
                .SelectMany(top => top.Menu?.Items.OfType<NativeMenuItem>() ?? Enumerable.Empty<NativeMenuItem>())
                .FirstOrDefault(i => i.Header == "Open Recent");
            if (openRecent == null) return;
            // fill the submenu declared in XAML: a replaced NativeMenu does not reach the macOS menu bar
            NativeMenu menu = openRecent.Menu;
            if (menu == null) return;
            menu.Items.Clear();
            var paths = vm.RecentProjects?.Paths ?? new List<string>();
            foreach (string path in paths)
            {
                string file = path;
                // "Game name — folder": the .agf is always called Game.agf, so the folder is what tells projects apart
                string folder = System.IO.Path.GetDirectoryName(file);
                menu.Add(new NativeMenuItem($"{System.IO.Path.GetFileName(folder)} — {folder}")
                {
                    Command = vm.OpenRecentProjectCommand,
                    CommandParameter = file,
                });
            }
            if (paths.Count == 0)
                menu.Add(new NativeMenuItem("No Recent Projects") { IsEnabled = false });
            else
            {
                menu.Add(new NativeMenuItemSeparator());
                menu.Add(new NativeMenuItem("Clear Menu") { Command = vm.ClearRecentProjectsCommand });
            }
        }

        private async Task CopyImageToClipboardAsync(AGS.Imaging.PixelImage image)
        {
            if (Clipboard == null) return;
            using var bitmap = Services.ImageConversion.ToBitmap(image, transparentMagenta: true);
            await Clipboard.SetBitmapAsync(bitmap);
        }

        /// <summary>The clipboard image as 32-bit BGRA, or null.</summary>
        private async Task<AGS.Imaging.PixelImage> GetClipboardImageAsync()
        {
            if (Clipboard == null) return null;
            using var bitmap = await Clipboard.TryGetBitmapAsync();
            if (bitmap == null) return null;
            return Services.ImageConversion.FromBitmap(bitmap);
        }

        private async Task<string> PickProjectFileAsync()
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open AGS game project",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("AGS game project") { Patterns = new[] { "*.agf" } } },
            });
            return files.FirstOrDefault()?.TryGetLocalPath();
        }

        private async Task<IReadOnlyList<string>> PickOpenFilesAsync(string title, string[] extensions)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = true,
                // an extension "*" allows any file name (e.g. SCI fonts "font.*"; the macOS panel only filters by extension)
                FileTypeFilter = new[] { new FilePickerFileType(string.Join(", ", extensions.Select(e => e == "*" ? "all files" : e.ToUpperInvariant())))
                    { Patterns = extensions.Select(e => e == "*" ? "*" : "*." + e).ToArray() } },
            });
            return files.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToList();
        }

        private async Task<string> PickFolderAsync(string title)
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title, AllowMultiple = false });
            return folders.FirstOrDefault()?.TryGetLocalPath();
        }

        private async Task<string> PickSaveFileAsync(string suggestedName, string[] extensions)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                SuggestedFileName = suggestedName,
                FileTypeChoices = extensions.Select(e => new FilePickerFileType(e.ToUpperInvariant()) { Patterns = new[] { "*." + e } }).ToArray(),
            });
            return file?.TryGetLocalPath();
        }


    }
}
