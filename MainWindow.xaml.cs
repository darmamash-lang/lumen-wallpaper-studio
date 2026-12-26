using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WallpaperStudio;

public partial class MainWindow : Window
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp", ".tif", ".tiff" };

    private readonly ObservableCollection<WallpaperImage> _images = [];
    private WallpaperImage? _selectedImage;
    private readonly Random _random = new();

    public MainWindow()
    {
        InitializeComponent();
        Gallery.ItemsSource = _images;
    }

    private void AddPhotos_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose wallpaper photos",
            Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            AddImages(dialog.FileNames);
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            AddImages(paths);
        }
    }

    private void AddImages(IEnumerable<string> paths)
    {
        var added = 0;
        foreach (var path in paths.Where(File.Exists)
                     .Where(path => SupportedExtensions.Contains(System.IO.Path.GetExtension(path))))
        {
            if (_images.Any(image => string.Equals(image.Path, path, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            try
            {
                using var stream = File.OpenRead(path);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = 720;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                _images.Add(new WallpaperImage(path));
                added++;
            }
            catch (Exception exception) when (exception is IOException or NotSupportedException)
            {
                StatusText.Text = $"Couldn't read {System.IO.Path.GetFileName(path)}: {exception.Message}";
            }
        }

        UpdateCollectionState();
        StatusText.Text = added > 0
            ? $"Added {added} photo{(added == 1 ? "" : "s")} to your collection."
            : _images.Count > 0 ? "Your collection is up to date." : "No supported photos were added.";

        if (_selectedImage is null && _images.Count > 0)
        {
            SelectImage(_images[0]);
        }
    }

    private void SelectWallpaper_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WallpaperImage image })
        {
            SelectImage(image);
        }
    }

    private void SelectImage(WallpaperImage image)
    {
        try
        {
            PreviewImage.Source = new BitmapImage(new Uri(image.Path));
            PreviewTitle.Text = image.Name;
            PreviewHint.Text = "Looking good on your desktop.";
            _selectedImage = image;
            SetWallpaperButton.IsEnabled = true;
            EmptyPreviewMark.Visibility = Visibility.Collapsed;
            StatusText.Text = $"Previewing {image.Name}.";
        }
        catch (Exception exception) when (exception is IOException or UriFormatException or NotSupportedException)
        {
            StatusText.Text = $"Couldn't preview {image.Name}: {exception.Message}";
        }
    }

    private void SetWallpaper_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedImage is null)
        {
            return;
        }

        try
        {
            WallpaperService.Set(_selectedImage.Path);
            StatusText.Text = $"Desktop updated with { _selectedImage.Name }.";
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
        {
            MessageBox.Show(this, $"Windows couldn't change the wallpaper.\n\n{exception.Message}",
                "Couldn't set wallpaper", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Shuffle_Click(object sender, RoutedEventArgs e)
    {
        if (_images.Count == 0)
        {
            return;
        }

        SelectImage(_images[_random.Next(_images.Count)]);
        SetWallpaper_Click(sender, e);
    }

    private void UpdateCollectionState()
    {
        var count = _images.Count;
        CollectionCount.Text = $"{count} photo{(count == 1 ? "" : "s")} · ready for a refresh";
        ShuffleButton.IsEnabled = count > 0;
    }
}
