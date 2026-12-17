using System.Windows;

namespace PhasmoSoloXP.App;

public partial class OverlayWindow : Window
{
    public OverlayWindow()
    {
        InitializeComponent();
    }

    public void UpdateContent(IEnumerable<string> evidence, IEnumerable<string> candidates)
    {
        OverlayEvidence.Text = evidence.Any()
            ? "Улики: " + string.Join(", ", evidence)
            : "Улики: —";
        OverlayCandidates.ItemsSource = candidates.ToArray();
    }

    private void Hide_Click(object sender, RoutedEventArgs e) => Hide();

    private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
            DragMove();
    }
}
