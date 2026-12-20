using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Confirmation and preview dialog shown after taking a screenshot.
/// Allows user to Save, Copy to clipboard, Open in an image editor, or Cancel.
/// </summary>
public sealed class ScreenshotPreviewWindow : Window
{
    private readonly BitmapSource _bitmap;

    public static void Present(BitmapSource bitmap)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var win = new ScreenshotPreviewWindow(bitmap);
            win.Show();
            win.Activate();
        });
    }

    public ScreenshotPreviewWindow(BitmapSource bitmap)
    {
        _bitmap = bitmap;
        WindowLifecycle.Track(this);

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        MaxWidth = 840;
        MaxHeight = 700;
        SizeToContent = SizeToContent.WidthAndHeight;
        this.Font("Theme.Font");
        FlowDirection = Theme.Direction;

        var root = new Border
        {
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16),
            Margin = new Thickness(20),
            Effect = new DropShadowEffect
            {
                BlurRadius = 24,
                ShadowDepth = 6,
                Direction = 270,
                Opacity = 0.25,
                Color = Theme.ShadowColor
            }
        }.Radius("Theme.RadiusXl");

        var stack = new StackPanel();

        // ── Header (Title + Dimensions + Close button) ──
        var header = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var title = UI.Text(L10n.T("Screenshot Captured"), 14, FontWeights.SemiBold, Theme.Ink);
        titleRow.Children.Add(title);

        var dimensions = UI.Text($"  •  {bitmap.PixelWidth} × {bitmap.PixelHeight} px", 12, FontWeights.Normal, Theme.Muted);
        dimensions.Margin = new Thickness(4, 0, 0, 0);
        titleRow.Children.Add(dimensions);

        header.Children.Add(titleRow);

        var closeBtn = UI.IconButton("", () => WindowLifecycle.CloseOnce(this), "Close", 24);
        Grid.SetColumn(closeBtn, 1);
        header.Children.Add(closeBtn);

        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        };

        stack.Children.Add(header);

        // ── Image Preview Area ──
        // Long and wide captures are taller or wider than the dialog can show at once, so they
        // scroll inside the preview instead of shrinking to an unreadable sliver.
        var previewImage = new Image
        {
            Source = bitmap,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        FrameworkElement previewContent;
        if (bitmap.PixelHeight > bitmap.PixelWidth * 2.2 && bitmap.PixelHeight > 900)
        {
            previewImage.Width = 340;
            previewImage.HorizontalAlignment = HorizontalAlignment.Center;
            previewImage.VerticalAlignment = VerticalAlignment.Top;
            previewContent = new ScrollViewer
            {
                Content = previewImage,
                MaxHeight = 420,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
        }
        else if (bitmap.PixelWidth > bitmap.PixelHeight * 2.2 && bitmap.PixelWidth > 1400)
        {
            previewImage.Height = 240;
            previewImage.HorizontalAlignment = HorizontalAlignment.Left;
            previewImage.VerticalAlignment = VerticalAlignment.Center;
            previewContent = new ScrollViewer
            {
                Content = previewImage,
                MaxWidth = 760,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            };
        }
        else
        {
            previewImage.MaxHeight = 420;
            previewImage.MaxWidth = 760;
            previewContent = previewImage;
        }

        var previewBorder = new Border
        {
            Background = Theme.Card,
            BorderBrush = Theme.Hairline,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 0, 14),
            Child = previewContent
        }.Radius("Theme.RadiusMedium");
        stack.Children.Add(previewBorder);

        // ── Action Buttons ──
        var actionsGrid = new Grid();
        actionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        actionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftActions = new StackPanel { Orientation = Orientation.Horizontal };
        var cancelBtn = UI.Button(L10n.T("Cancel"), () => WindowLifecycle.CloseOnce(this));
        cancelBtn.Margin = new Thickness(0, 0, 8, 0);
        leftActions.Children.Add(cancelBtn);
        actionsGrid.Children.Add(leftActions);

        var rightActions = new StackPanel { Orientation = Orientation.Horizontal };

        // Open in Editor
        var editBtn = UI.Button(L10n.T("Edit"), OnEdit, primary: false, icon: Catalog.Icons.Edit);
        editBtn.Margin = new Thickness(0, 0, 8, 0);
        rightActions.Children.Add(editBtn);

        // Copy to Clipboard
        var copyBtn = UI.Button(L10n.T("Copy"), OnCopy, primary: false, icon: Catalog.Icons.Copy);
        copyBtn.Margin = new Thickness(0, 0, 8, 0);
        rightActions.Children.Add(copyBtn);

        // Save to Disk
        var saveBtn = UI.Button(L10n.T("Save"), OnSave, primary: true, icon: "\uE74E");
        rightActions.Children.Add(saveBtn);

        Grid.SetColumn(rightActions, 2);
        actionsGrid.Children.Add(rightActions);

        stack.Children.Add(actionsGrid);

        // In-app image tools on a temp copy of the screenshot.
        var toolsLabel = UI.Text(L10n.T("Edit with Adawat"), 11.5, FontWeights.SemiBold, Theme.Muted);
        toolsLabel.Margin = new Thickness(0, 14, 0, 6);
        stack.Children.Add(toolsLabel);
        var toolsPanel = new WrapPanel();
        void AddTool(string label, string icon, string toolName)
        {
            var button = UI.Button(L10n.T(label), () => OnTool(toolName), primary: false, icon: icon);
            button.Margin = new Thickness(0, 0, 8, 8);
            button.ToolTip = L10n.T($"Open {label} on this screenshot");
            toolsPanel.Children.Add(button);
        }
        AddTool("Edit Photo", Catalog.Icons.Edit, "edit");
        AddTool("Annotate", Catalog.Icons.Annotate, "annotate");
        AddTool("Crop", Catalog.Icons.Crop, "crop");
        AddTool("Add Background", Catalog.Icons.Background, "frame");
        AddTool("Redact", Catalog.Icons.Redact, "redact");
        AddTool("Compress", Catalog.Icons.Compress, "compress");
        AddTool("Edit Metadata", Catalog.Icons.Metadata, "metadata");
        stack.Children.Add(toolsPanel);

        root.Child = stack;
        Content = root;

        // Dismiss when user clicks outside
        Deactivated += (_, _) =>
        {
            if (!WindowLifecycle.CanAutoClose(this)) return;
            WindowLifecycle.CloseOnce(this);
        };

        // Keyboard shortcuts
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                WindowLifecycle.CloseOnce(this);
            }
            else if (e.Key == Key.Enter || (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) != 0))
            {
                OnSave();
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                OnCopy();
            }
            else if (e.Key == Key.E && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                OnEdit();
            }
        };
    }

    private void OnSave()
    {
        WindowLifecycle.CloseOnce(this);
        ScreenCapture.SaveScreenshot(_bitmap);
    }

    private void OnCopy()
    {
        WindowLifecycle.CloseOnce(this);
        ScreenCapture.CopyToClipboard(_bitmap);
    }

    private void OnEdit()
    {
        WindowLifecycle.CloseOnce(this);
        ScreenCapture.OpenInEditor(_bitmap);
    }

    private void OnTool(string toolName)
    {
        WindowLifecycle.CloseOnce(this);
        ScreenCapture.OpenWithTool(_bitmap, toolName);
    }
}

