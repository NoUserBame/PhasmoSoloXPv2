using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PhasmoSoloXP.App;

internal sealed class RegionDialog : Window
{
    private readonly TextBox[] _fields;

    public System.Drawing.Rectangle? SelectedRegion { get; private set; }

    public RegionDialog()
    {
        Title = "Область захвата экрана";
        Width = 340;
        Height = 260;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(23, 28, 41));
        Foreground = Brushes.White;

        var grid = new Grid { Margin = new Thickness(16) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.Children.Add(new TextBlock
        {
            Text = "Введите координаты области экрана (X, Y, ширина, высота).",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        });

        var fieldsPanel = new UniformGrid { Columns = 2 };
        var labels = new[] { "X", "Y", "Ширина", "Высота" };
        var defaults = new[] { "0", "0", "800", "600" };
        _fields = new TextBox[labels.Length];
        for (var index = 0; index < labels.Length; index++)
        {
            var fieldStack = new StackPanel { Margin = new Thickness(4) };
            fieldStack.Children.Add(new TextBlock { Text = labels[index] });
            _fields[index] = new TextBox { Text = defaults[index] };
            fieldStack.Children.Add(_fields[index]);
            fieldsPanel.Children.Add(fieldStack);
        }
        Grid.SetRow(fieldsPanel, 1);
        grid.Children.Add(fieldsPanel);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var capture = new Button { Content = "Захватить", IsDefault = true, Margin = new Thickness(4) };
        capture.Click += Capture_Click;
        var cancel = new Button { Content = "Отмена", IsCancel = true, Margin = new Thickness(4) };
        buttons.Children.Add(capture);
        buttons.Children.Add(cancel);
        Grid.SetRow(buttons, 2);
        grid.Children.Add(buttons);
        Content = grid;
    }

    private void Capture_Click(object sender, RoutedEventArgs e)
    {
        var values = _fields.Select(field =>
            int.TryParse(field.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : (int?)null).ToArray();
        if (values.Any(value => value is null) || values[2] <= 0 || values[3] <= 0)
        {
            MessageBox.Show(this, "Введите целые координаты и положительные ширину и высоту.",
                "Неверная область", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SelectedRegion = new System.Drawing.Rectangle(values[0]!.Value, values[1]!.Value,
            values[2]!.Value, values[3]!.Value);
        DialogResult = true;
    }
}
