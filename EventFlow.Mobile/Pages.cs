using Microsoft.Maui.Controls.Shapes;

namespace EventFlow.Mobile;

static class Theme
{
    public static readonly Color Ink = Color.FromArgb("#14325C"), Paper = Color.FromArgb("#F3F6FA"), Flag = Color.FromArgb("#F2B705");

    public static Label Text(string text, double size = 15, bool bold = false) =>
        new() { Text = text, FontSize = size, TextColor = Ink, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None };

    public static Entry Input(string hint, bool secret = false) =>
        new() { Placeholder = hint, IsPassword = secret, TextColor = Ink, BackgroundColor = Colors.White };

    public static Button Action(string text, Func<Task> run)
    {
        var b = new Button { Text = text, BackgroundColor = Ink, TextColor = Colors.White, CornerRadius = 8 };
        b.Clicked += async (_, _) =>
        {
            b.IsEnabled = false;
            await Safe((Page)b.Window.Page!, run);
            b.IsEnabled = true;
        };
        return b;
    }

    public static async Task Safe(Page page, Func<Task> run)
    {
        try { await run(); }
        catch (HttpRequestException) { await page.DisplayAlertAsync("No connection", "Start the API on your PC, then try again.", "OK"); }
        catch (Exception ex) { await page.DisplayAlertAsync("Could not finish", ex.Message, "OK"); }
    }
}

public class LoginPage : ContentPage
{
    public LoginPage()
    {
        Title = "EventFlow";
        BackgroundColor = Theme.Paper;
        var name = Theme.Input("Full name (new accounts only)");
        var regNo = Theme.Input("Registration number (new accounts only)");
        var email = Theme.Input("University email");
        email.Keyboard = Keyboard.Email;
        var password = Theme.Input("Password (8 or more characters)", true);
        var invite = Theme.Input("Invite code (if you have no university email)");

        var university = new Picker { Title = "Your university (new accounts only)", ItemDisplayBinding = new Binding("Name"), TextColor = Theme.Ink };
        Appearing += async (_, _) => await Theme.Safe(this, async () => university.ItemsSource = await Api.Universities());

        async Task LogIn()
        {
            await Api.Login(email.Text ?? "", password.Text ?? "");
            password.Text = "";
            await Navigation.PushAsync(Api.Role switch { "SuperAdmin" => (Page)new UniversitiesPage(), "Admin" or "Focal" => new AdminEventsPage(), _ => new EventsPage() });
        }

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 12, MaximumWidthRequest = 420,
                Children =
                {
                    Theme.Text("Campus events, one tap to join", 26, true), name, regNo, university, invite, email, password,
                    Theme.Action("Log in", LogIn),
                    Theme.Action("Create account", async () =>
                    {
                        if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(email.Text)) throw new Exception("Enter your name and email.");
                        if (string.IsNullOrWhiteSpace(regNo.Text)) throw new Exception("Enter your registration number.");
                        if (university.SelectedItem is not Uni uni) throw new Exception("Choose your university.");
                        await Api.SignUp(name.Text, email.Text, password.Text ?? "", uni.Id, invite.Text ?? "", regNo.Text);
                        await LogIn();
                    })
                }
            }
        };
    }
}

public class EventsPage : ContentPage
{
    readonly CollectionView list = new() { SelectionMode = SelectionMode.Single };

    public EventsPage()
    {
        Title = "Upcoming events";
        BackgroundColor = Theme.Paper;
        list.EmptyView = Theme.Text("No published events yet. Check back soon.");
        list.ItemTemplate = new DataTemplate(() =>
        {
            var date = Theme.Text("", 14, true);
            date.SetBinding(Label.TextProperty, nameof(EventItem.Start), stringFormat: "{0:dd\nMMM}");
            date.HorizontalTextAlignment = TextAlignment.Center;
            var title = Theme.Text("", 18, true);
            title.SetBinding(Label.TextProperty, nameof(EventItem.Title));
            var venue = Theme.Text("");
            venue.SetBinding(Label.TextProperty, nameof(EventItem.Venue));

            var row = new Grid { ColumnDefinitions = { new(56), new(GridLength.Star) }, ColumnSpacing = 12 };
            row.Add(new ContentView { BackgroundColor = Theme.Flag, Content = date, Padding = 6, VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(new VerticalStackLayout { Children = { title, venue } }, 1);
            return new Border { Content = row, Padding = 12, Margin = new Thickness(12, 6), BackgroundColor = Colors.White, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 } };
        });
        list.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is not EventItem item) return;
            list.SelectedItem = null;
            await Navigation.PushAsync(new EventPage(item));
        };
        Content = list;
        ToolbarItems.Add(new ToolbarItem("My activity", null, async () => await Navigation.PushAsync(new MinePage())));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () => list.ItemsSource = await Api.Events());
    }
}

public class EventPage : ContentPage
{
    readonly EventItem item;
    readonly Button toggle;
    bool registered;

    public EventPage(EventItem e)
    {
        item = e;
        Title = e.Title;
        BackgroundColor = Theme.Paper;
        toggle = Theme.Action("Register", async () =>
        {
            if (registered) await Api.Cancel(item.Id); else await Api.Register(item.Id);
            await Refresh();
        });
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 10,
                Children =
                {
                    Theme.Text(e.Title, 26, true),
                    Theme.Text($"{e.Start:dddd, dd MMMM yyyy, h:mm tt} to {e.End:h:mm tt}"),
                    Theme.Text($"Venue: {e.Venue}"),
                    Theme.Text($"Department: {e.Department}\nFocal person: {e.FocalPerson}"),
                    Theme.Text(e.Description),
                    Theme.Text($"Register by {e.Deadline:dd MMMM, h:mm tt}", 14, true),
                    toggle,
                    Theme.Action("Volunteer or join a team", () => Navigation.PushAsync(new JoinPage(item)))
                }
            }
        };
    }

    async Task Refresh()
    {
        registered = await Api.IsRegistered(item.Id);
        toggle.Text = registered ? "Cancel registration" : "Register";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, Refresh);
    }
}
