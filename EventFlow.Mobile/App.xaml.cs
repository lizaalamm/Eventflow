namespace EventFlow.Mobile;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override Window CreateWindow(IActivationState? state) =>
        new(new NavigationPage(new LoginPage()) { BarBackgroundColor = Theme.Ink, BarTextColor = Colors.White });
}
