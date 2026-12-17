using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PhasmoSoloXP.App;

internal sealed class CapturePreviewWindow : Window
{
    public CapturePreviewWindow(BitmapSource image)
    {
        Title = "Захват области — распознавание экспериментально";
        Width = 900;
        Height = 650;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(13, 16, 24));
        Content = new DockPanel
        {
            Margin = new Thickness(12),
            Children =
            {
                new TextBlock
                {
                    Text = "Изображение только показывается. OCR/распознавание игровых элементов не реализовано.",
                    Foreground = Brushes.White,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 10)
                },
                new ScrollViewer
                {
                    Content = new Image { Source = image, Stretch = Stretch.Uniform }
                }
            }
        };
        DockPanel.SetDock(((DockPanel)Content).Children[0], Dock.Top);
    }
}
