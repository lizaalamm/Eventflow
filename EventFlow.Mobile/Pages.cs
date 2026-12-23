using Microsoft.Maui.Controls.Shapes;

namespace EventFlow.Mobile;

static class Theme
{
    public static readonly Color Ink = Color.FromArgb("#172554"), Paper = Color.FromArgb("#F8FAFC"), Flag = Color.FromArgb("#4568DC");
    public static readonly Color Blue = Color.FromArgb("#4568DC"), Lavender = Color.FromArgb("#EEF2FF");

    public static Label Text(string text, double size = 15, bool bold = false) =>
        new() { Text = text, FontSize = size, TextColor = Ink, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None };

    public static Entry Input(string hint, bool secret = false) =>
        new() { Placeholder = hint, IsPassword = secret, TextColor = Ink, BackgroundColor = Colors.White };

    public static Button Action(string text, Func<Task> run)
    {
        var b = new Button { Text = text, BackgroundColor = Ink, TextColor = Colors.White, CornerRadius = 14 };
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
            try { await Api.Login(email.Text ?? "", password.Text ?? ""); }
            catch (PendingLogin)
            {
                Api.PendingPassword = password.Text ?? "";
                await Navigation.PushAsync(new PendingPage(email.Text ?? ""));
                return;
            }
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
                    }),
                    Theme.Action("Register your university", async () => await Navigation.PushAsync(new RegisterUniPage()))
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
            date.TextColor = Colors.White;
            var title = Theme.Text("", 18, true);
            title.SetBinding(Label.TextProperty, nameof(EventItem.Title));
            var venue = Theme.Text("");
            venue.SetBinding(Label.TextProperty, nameof(EventItem.Venue));

            var row = new Grid { ColumnDefinitions = { new(56), new(GridLength.Star) }, ColumnSpacing = 12 };
            row.Add(new ContentView { BackgroundColor = Theme.Flag, Content = date, Padding = 6, VerticalOptions = LayoutOptions.Center }, 0);
            row.Add(new VerticalStackLayout { Children = { title, venue } }, 1);
            return new Border { Content = row, Padding = 12, Margin = new Thickness(12, 6), BackgroundColor = Colors.White, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 } };
        });
        list.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is not EventItem item) return;
            list.SelectedItem = null;
            await Navigation.PushAsync(new EventPage(item));
        };
        Content = list;
        ToolbarItems.Add(new ToolbarItem("My activity", null, async () => await Navigation.PushAsync(new MinePage())));
        ToolbarItems.Add(new ToolbarItem("Profile", null, async () => await Navigation.PushAsync(new ProfilePage())));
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


/// <summary>Screen 2 of signup: "You're almost in!" — 3-step progress + live status polling.</summary>
public class PendingPage : ContentPage
{
    readonly string email;
    readonly Label university = Theme.Text("…", 17, true);
    readonly Label submitted = Theme.Text("", 14);
    readonly Label state;
    readonly Label note = Theme.Text("Checking for updates…", 13);

    public PendingPage(string email)
    {
        this.email = email;
        Title = "Pending approval";
        BackgroundColor = Theme.Paper;
        state = Theme.Text("Pending", 15, true);
        state.TextColor = Color.FromArgb("#B45309");

        static Label Step(string text, bool done, bool now) => new()
        {
            Text = (done ? "✓  " : now ? "•  " : "○  ") + text,
            FontSize = 15,
            TextColor = done ? Color.FromArgb("#0F9D58") : now ? Theme.Ink : Colors.Gray
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 12, MaximumWidthRequest = 420,
                Children =
                {
                    Theme.Text("You're almost in!", 26, true),
                    Theme.Text("Your account request has been sent to your university administrator."),
                    new Border
                    {
                        Padding = 16, StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 14 },
                        BackgroundColor = Colors.White,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 6,
                            Children =
                            {
                                new Label { Text = "UNIVERSITY", FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Colors.Gray },
                                university, submitted, state,
                                new Label { Text = $"Student · {email}", FontSize = 13, TextColor = Colors.Gray }
                            }
                        }
                    },
                    new Border
                    {
                        Padding = 16, Margin = new Thickness(0, 4, 0, 0), StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 14 },
                        BackgroundColor = Colors.White,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 10,
                            Children =
                            {
                                new Label { Text = "REGISTRATION PROGRESS", FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Colors.Gray },
                                Step("Account created", true, false),
                                Step("Admin reviewing request", false, true),
                                Step("Account approved", false, false)
                            }
                        }
                    },
                    note,
                    Theme.Action("Check status", Check),
                    Theme.Action("Back to login", async () =>
                    {
                        Api.PendingEmail = "";
                        await Navigation.PopAsync();
                    })
                }
            }
        };
    }

    async Task Check()
    {
        var info = await Api.Status(email);
        university.Text = string.IsNullOrWhiteSpace(info.University) ? "Your university" : info.University;
        submitted.Text = $"Submitted {info.CreatedAt:dd MMMM yyyy}";
        switch (info.Status)
        {
            case "Approved":
                state.Text = "Approved"; state.TextColor = Color.FromArgb("#0F9D58");
                note.Text = "Your account was approved - logging you in…";
                await Api.Login(email, Api.PendingPassword);
                await Navigation.PushAsync(new EventsPage());
                return;
            case "Rejected":
                state.Text = "Rejected"; state.TextColor = Color.FromArgb("#DC2626");
                note.Text = string.IsNullOrWhiteSpace(info.Reason)
                    ? "Your request was declined by your university admin."
                    : "Declined: " + info.Reason;
                return;
            default:
                state.Text = "Pending"; state.TextColor = Color.FromArgb("#B45309");
                note.Text = "Still waiting for your administrator.";
                return;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            var info = await Api.Status(email);
            university.Text = string.IsNullOrWhiteSpace(info.University) ? "Your university" : info.University;
            submitted.Text = $"Submitted {info.CreatedAt:dd MMMM yyyy}";
            if (info.Status == "Approved")
            {
                await Api.Login(email, Api.PendingPassword);
                await Navigation.PushAsync(new EventsPage());
            }
            else if (info.Status == "Rejected")
            {
                state.Text = "Rejected"; state.TextColor = Color.FromArgb("#DC2626");
                note.Text = string.IsNullOrWhiteSpace(info.Reason)
                    ? "Your request was declined."
                    : "Declined: " + info.Reason;
            }
        });
    }
}

/// <summary>Student profile: who you are, your university, sign out.</summary>
public class ProfilePage : ContentPage
{
    readonly Entry currentPw = Theme.Input("Current password", true);
    readonly Entry newPw = Theme.Input("New password (8 or more characters)", true);
    readonly Entry repeatPw = Theme.Input("Repeat new password", true);

    public ProfilePage()
    {
        Title = "Profile";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 12, MaximumWidthRequest = 420,
                Children =
                {
                    new Border
                    {
                        Padding = 18, StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 16 },
                        BackgroundColor = Colors.White,
                        Content = new VerticalStackLayout
                        {
                            Spacing = 6,
                            Children =
                            {
                                Theme.Text(Api.Name == "" ? "Student" : Api.Name, 22, true),
                                Theme.Text(Api.Email, 15),
                                Theme.Text(string.IsNullOrWhiteSpace(Api.University) ? "Your university" : Api.University, 15),
                                new Label { Text = Api.Role == "Student" ? "Student account · approved" : Api.Role + " account", FontSize = 13, TextColor = Colors.Gray }
                            }
                        }
                    },
                    Theme.Text("Change password", 18, true),
                    currentPw, newPw, repeatPw,
                    Theme.Action("Update password", async () =>
                    {
                        if (string.IsNullOrWhiteSpace(currentPw.Text)) throw new Exception("Enter your current password.");
                        if ((newPw.Text ?? "").Length < 8) throw new Exception("New password needs 8 or more characters.");
                        if (newPw.Text != repeatPw.Text) throw new Exception("New passwords do not match.");
                        await Api.ChangePassword(currentPw.Text, newPw.Text);
                        currentPw.Text = newPw.Text = repeatPw.Text = "";
                        await DisplayAlertAsync("Password updated", "Use the new password next time you log in.", "OK");
                    }),
                    Theme.Action("Sign out", async () =>
                    {
                        Api.Logout();
                        await Navigation.PopToRootAsync();
                    })
                }
            }
        };
    }
}

/// <summary>Public request: put a university on EventFlow - mirrors web register-uni.</summary>
public class RegisterUniPage : ContentPage
{
    public RegisterUniPage()
    {
        Title = "Register university";
        BackgroundColor = Theme.Paper;
        var adminName = Theme.Input("Your full name");
        var uni = Theme.Input("University name");
        var email = Theme.Input("University email");
        email.Keyboard = Keyboard.Email;
        var domain = Theme.Input("Email domain, for example beaconlight.edu");
        var pw = Theme.Input("Password (8 or more characters)", true);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 12, MaximumWidthRequest = 420,
                Children =
                {
                    Theme.Text("Put your university on EventFlow", 24, true),
                    Theme.Text("Your request goes to the platform team. The university admin account is created once it is approved."),
                    adminName, uni, email, domain, pw,
                    Theme.Action("Send request", async () =>
                    {
                        if (string.IsNullOrWhiteSpace(adminName.Text)) throw new Exception("Enter your name.");
                        if (string.IsNullOrWhiteSpace(uni.Text)) throw new Exception("Enter the university name.");
                        if (!(email.Text ?? "").Contains('@')) throw new Exception("Enter a valid email.");
                        if ((pw.Text ?? "").Length < 8) throw new Exception("Password needs 8 or more characters.");
                        var msg = await Api.RegisterUniversity(uni.Text!.Trim(), adminName.Text!.Trim(),
                            email.Text!.Trim().ToLower(), pw.Text!, (domain.Text ?? "").Trim().TrimStart('@').ToLower());
                        await DisplayAlertAsync("Request submitted", msg, "OK");
                        await Navigation.PopAsync();
                    })
                }
            }
        };
    }
}

