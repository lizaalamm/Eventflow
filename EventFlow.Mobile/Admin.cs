using System.Net.Http.Json;
using Microsoft.Maui.Controls.Shapes;

namespace EventFlow.Mobile;

public record AdminEvent(int Id, string Title, string Status, string Remarks,
    string Category = "", string Department = "", string FocalPerson = "", string Description = "",
    string Venue = "", DateTime Start = default, DateTime End = default, DateTime Deadline = default,
    int Limit = 100, int VolunteersNeeded = 0, decimal Fee = 0, int Registered = 0);
public record Org(int Id, string Name, bool IsApproved, string InviteCode);
public record TeamRow(int Id, string Name, decimal Fee, bool IsPaid, string PaymentRef);

public static partial class Api
{
    public static string Role { get; private set; } = "";
    public static string Name = "", Email = "", University = "";
    public static string PendingEmail = "", PendingPassword = "";
    public static async Task<List<AdminEvent>> AdminEvents() => (await Http.GetFromJsonAsync<List<AdminEvent>>("admin/events", Json))!;
    public static async Task<List<Org>> Orgs() => (await Http.GetFromJsonAsync<List<Org>>("super/organizations", Json))!;
    public static async Task<List<TeamRow>> Teams(int eventId) => (await Http.GetFromJsonAsync<List<TeamRow>>($"admin/events/{eventId}/teams", Json))!;
    public static async Task Act(string path) => await Check(await Http.PostAsync(path, null));
    public static async Task Review(int id, bool approve, string remarks) =>
        await Check(await Http.PostAsJsonAsync($"admin/events/{id}/review", new { approve, remarks }));
}

public class UniversitiesPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public UniversitiesPage()
    {
        Title = "Universities";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem("Requests", null, async () => await Navigation.PushAsync(new UniRequestsPage())));
        ToolbarItems.Add(new ToolbarItem("Users", null, async () => await Navigation.PushAsync(new UsersPage())));
        ToolbarItems.Add(new ToolbarItem("Profile", null, async () => await Navigation.PushAsync(new ProfilePage())));
        ToolbarItems.Add(new ToolbarItem("New", null, async () => await AddUniversity()));
        ToolbarItems.Add(new ToolbarItem("Sign out", null, async () => await SignOut()));
    }

    async Task AddUniversity()
    {
        var name = await DisplayPromptAsync("New university", "University name");
        if (string.IsNullOrWhiteSpace(name)) return;
        var domain = await DisplayPromptAsync(name, "Email domain, for example beaconlight.edu");
        if (string.IsNullOrWhiteSpace(domain)) return;
        await Theme.Safe(this, async () =>
        {
            var a = await Api.AddUniversity(name.Trim(), domain.Trim().TrimStart('@').ToLower());
            await DisplayAlertAsync("University created",
                $"Admin credentials for {a.Email}\nPassword: {a.Password}\n\nSave these now - shown only once.", "OK");
            OnAppearing();
        });
    }

    async Task SignOut()
    {
        Api.Logout();
        await Navigation.PopToRootAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            foreach (var o in await Api.Orgs())
            {
                body.Add(Theme.Text($"{o.Name}: {(o.IsApproved ? "approved" : "waiting")}. Invite code {(o.InviteCode == "" ? "none" : o.InviteCode)}", 16, true));
                body.Add(Theme.Action(o.IsApproved ? "Suspend" : "Approve", async () =>
                {
                    await Api.Act($"super/organizations/{o.Id}/{(o.IsApproved ? "suspend" : "approve")}");
                    OnAppearing();
                }));
                body.Add(Theme.Action("Allot admin credentials", async () =>
                {
                    var a = await Api.AllotAdmin(o.Id);
                    await DisplayAlertAsync("Admin credentials", $"Email: {a.Email}\nPassword: {a.Password}\n\nSave these now - shown only once.", "OK");
                }));
            }
        });
    }
}

public class AdminEventsPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public AdminEventsPage()
    {
        Title = "Events";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem("Overview", null, async () => await Navigation.PushAsync(new AdminOverviewPage())));
        ToolbarItems.Add(new ToolbarItem("Requests", null, async () => await Navigation.PushAsync(new AccessRequestsPage())));
        ToolbarItems.Add(new ToolbarItem("Create", null, async () => await Navigation.PushAsync(new EventFormPage())));
        ToolbarItems.Add(new ToolbarItem("Students", null, async () => await Navigation.PushAsync(new StudentsPage())));
        ToolbarItems.Add(new ToolbarItem("Enroll", null, async () => await EnrollStudent()));
        ToolbarItems.Add(new ToolbarItem("Profile", null, async () => await Navigation.PushAsync(new ProfilePage())));
        ToolbarItems.Add(new ToolbarItem("Sign out", null, async () => { Api.Logout(); await Navigation.PopToRootAsync(); }));
    }

    async Task EnrollStudent()
    {
        var name = await DisplayPromptAsync("Enroll student", "Full name");
        if (string.IsNullOrWhiteSpace(name)) return;
        var email = await DisplayPromptAsync(name, "University email");
        if (string.IsNullOrWhiteSpace(email)) return;
        var regNo = await DisplayPromptAsync(name, "Registration number");
        if (string.IsNullOrWhiteSpace(regNo)) return;
        await Theme.Safe(this, async () =>
        {
            var password = await Api.EnrollStudent(name.Trim(), email.Trim().ToLower(), regNo.Trim());
            await DisplayAlertAsync("Student enrolled",
                $"{name}\nEmail: {email}\nGenerated password: {password}\n\nShare these with the student.", "OK");
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            foreach (var e in await Api.AdminEvents())
            {
                body.Add(Theme.Text($"{e.Title} ({e.Status}){(e.Remarks == "" ? "" : ", reason: " + e.Remarks)}", 16, true));
                body.Add(Theme.Action("Manage", () => Manage(e)));
            }
        });
    }

    async Task Manage(AdminEvent e)
    {
        var options = new List<string>();
        if (e.Status is "Draft" or "Rejected") options.Add("Submit for approval");
        if (Api.Role != "Focal")
        {
            if (e.Status == "Submitted") { options.Add("Approve"); options.Add("Reject"); }
            if (e.Status is "Approved" or "Draft") options.Add("Publish");
            options.Add("Cancel event");
        }
        var canEdit = e.Status is "Draft" or "Rejected" or "Submitted" or "Approved"
            && (Api.Role != "Focal" || e.Status is "Draft" or "Rejected");
        var canDelete = e.Status is "Draft" or "Rejected" && Api.Role != "Focal";
        if (canEdit) options.Add("Edit details");
        options.Add("Participants");
        options.Add("Competitions");
        if (canDelete) options.Add("Delete event");
        options.Add("Payments");
        options.Add("Check in a student");
        var path = $"admin/events/{e.Id}";
        switch (await DisplayActionSheetAsync(e.Title, "Close", null, options.ToArray()))
        {
            case "Submit for approval": await Api.Act(path + "/submit"); break;
            case "Approve": await Api.Review(e.Id, true, ""); break;
            case "Reject":
                var why = await DisplayPromptAsync("Reject event", "Reason");
                if (!string.IsNullOrWhiteSpace(why)) await Api.Review(e.Id, false, why);
                break;
            case "Publish": await Api.Act(path + "/publish"); break;
            case "Cancel event": await Api.Act(path + "/cancel"); break;
            case "Edit details": await Navigation.PushAsync(new EventFormPage(e)); return;
            case "Participants": await Navigation.PushAsync(new ParticipantsPage(e.Id, e.Title)); return;
            case "Competitions": await Navigation.PushAsync(new CompetitionsPage(e.Id, e.Title)); return;
            case "Delete event":
                var sure = await DisplayAlertAsync("Delete " + e.Title + "?",
                    "The event and its competitions, resources and budgets are removed. This cannot be undone.", "Delete", "Keep");
                if (!sure) return;
                await Api.DeleteEvent(e.Id);
                break;
            case "Payments": await Navigation.PushAsync(new PaymentsPage(e)); return;
            case "Check in a student":
                var code = await DisplayPromptAsync("Check in", "Code from the student app, for example EF-1-7");
                var parts = (code ?? "").Trim().ToUpper().Split('-');
                if (parts.Length != 3 || parts[0] != "EF" || parts[1] != e.Id.ToString() || !int.TryParse(parts[2], out var uid))
                    throw new Exception("That code is not for this event.");
                await Api.Act($"{path}/attendance/{uid}");
                break;
            default: return;
        }
        OnAppearing();
    }
}

public class AccessRequestsPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public AccessRequestsPage()
    {
        Title = "Access requests";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var list = await Api.AccessRequests();
            if (list.Count == 0) body.Add(Theme.Text("No pending requests - students show up here when they sign up.", 16));
            foreach (var r in list)
            {
                body.Add(Theme.Text($"{r.Name} - {r.Email}", 16, true));
                body.Add(Theme.Text($"Reg {r.RegNo} - {r.Department} - {r.Program} - {r.Status} - {r.CreatedAt:dd MMM yyyy}", 14));
                if (r.Status == "Pending")
                {
                    body.Add(Theme.Action("Approve", async () =>
                    {
                        await Api.DecideRequest(r.Id, true);
                        await DisplayAlertAsync("Approved", $"{r.Name} can now log in.", "OK");
                        OnAppearing();
                    }));
                    body.Add(Theme.Action("Reject", async () =>
                    {
                        var why = await DisplayPromptAsync($"Reject {r.Name}", "Reason (shown to the student)");
                        if (why is null) return;
                        await Api.DecideRequest(r.Id, false, why);
                        OnAppearing();
                    }));
                }
                else if (!string.IsNullOrWhiteSpace(r.RejectReason))
                {
                    body.Add(Theme.Text($"Rejected: {r.RejectReason}", 13));
                }
            }
        });
    }
}

public class UniRequestsPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public UniRequestsPage()
    {
        Title = "University requests";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var list = await Api.UniRequests();
            if (list.Count == 0) body.Add(Theme.Text("No universities waiting for approval.", 16));
            foreach (var u in list)
            {
                body.Add(Theme.Text(u.Name, 16, true));
                body.Add(Theme.Text($"Admin {u.AdminEmail} - @{u.EmailDomain}", 14));
                body.Add(Theme.Action("Approve", async () =>
                {
                    await Api.OrgAction(u.Id, "approve");
                    await DisplayAlertAsync("Approved", $"{u.Name} is live - its admin can log in now.", "OK");
                    OnAppearing();
                }));
                body.Add(Theme.Action("Reject", async () =>
                {
                    var ok = await DisplayAlertAsync($"Reject {u.Name}?", "The request and its admin account are removed.", "Reject", "Keep");
                    if (!ok) return;
                    await Api.OrgAction(u.Id, "reject");
                    OnAppearing();
                }));
            }
        });
    }
}

public class UsersPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public UsersPage()
    {
        Title = "Users";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            foreach (var u in await Api.Users())
            {
                body.Add(Theme.Text($"{u.Name} - {u.Email} - {u.Role} - {u.Status}{(u.University == "" ? "" : " - " + u.University)}", 15));
                body.Add(Theme.Action("Reset password", async () =>
                {
                    var ok = await DisplayAlertAsync("Reset password for " + u.Email + "?",
                        "A new one-time password is generated and shown once. The old password stops working.", "Reset", "Keep");
                    if (!ok) return;
                    var pw = await Api.ResetPassword(u.Id);
                    await DisplayAlertAsync("New password", $"Email: {u.Email}\nPassword: {pw}\n\nSave these now - shown only once.", "OK");
                }));
            }
        });
    }
}

public class PaymentsPage : ContentPage
{
    readonly AdminEvent ev;
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public PaymentsPage(AdminEvent e)
    {
        ev = e;
        Title = "Payments";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            foreach (var t in await Api.Teams(ev.Id))
            {
                var state = t.IsPaid ? "paid" : t.PaymentRef == "" ? "no reference yet" : "reference " + t.PaymentRef;
                body.Add(Theme.Text($"{t.Name}: Rs. {t.Fee}, {state}", 16, true));
                if (!t.IsPaid && t.PaymentRef != "")
                {
                    body.Add(Theme.Action("Mark paid", async () => { await Api.Act($"admin/events/{ev.Id}/teams/{t.Id}/paid"); OnAppearing(); }));
                    body.Add(Theme.Action("Reject payment", async () => { await Api.Act($"admin/events/{ev.Id}/teams/{t.Id}/reject-payment"); OnAppearing(); }));
                }
            }
        });
    }
}


/// <summary>Create or edit an event - mirrors the web admin event form.</summary>
public class EventFormPage : ContentPage
{
    readonly AdminEvent? edit;
    readonly Entry title = Theme.Input("Title");
    readonly Entry department = Theme.Input("Department");
    readonly Entry focal = Theme.Input("Focal person");
    readonly Entry venue = Theme.Input("Venue");
    readonly Editor description = new() { Placeholder = "What is this event about?", TextColor = Theme.Ink, BackgroundColor = Colors.White, HeightRequest = 96 };
    readonly Picker category = new() { Title = "Category", TextColor = Theme.Ink };
    readonly DatePicker startDate = new(), endDate = new(), deadlineDate = new();
    readonly TimePicker startTime = new() { Format = "HH:mm" }, endTime = new() { Format = "HH:mm" };
    readonly Entry limit = Theme.Input("Participant limit");
    readonly Entry fee = Theme.Input("Fee in Rs (0 for free)");
    readonly Entry volunteers = Theme.Input("Volunteers needed");

    public EventFormPage(AdminEvent? existing = null)
    {
        edit = existing;
        Title = existing == null ? "Create event" : "Edit event";
        BackgroundColor = Theme.Paper;
        category.ItemsSource = new[] { "Workshops", "Seminars", "Competitions", "Sports", "Social", "Conferences" };

        if (existing == null)
        {
            category.SelectedIndex = 1;
            startDate.Date = endDate.Date = DateTime.Today.AddDays(7);
            deadlineDate.Date = DateTime.Today.AddDays(6);
            startTime.Time = new TimeSpan(9, 0, 0);
            endTime.Time = new TimeSpan(17, 0, 0);
            limit.Text = "100";
            fee.Text = "0";
            volunteers.Text = "0";
        }
        else
        {
            title.Text = existing.Title;
            department.Text = existing.Department;
            focal.Text = existing.FocalPerson;
            venue.Text = existing.Venue;
            description.Text = existing.Description;
            category.SelectedItem = string.IsNullOrWhiteSpace(existing.Category) ? "Seminars" : existing.Category;
            var st = existing.Start == default ? DateTime.Today.AddDays(7) : existing.Start;
            var en = existing.End == default ? st : existing.End;
            var dl = existing.Deadline == default ? DateTime.Today : existing.Deadline;
            startDate.Date = st.Date;
            startTime.Time = st.TimeOfDay;
            endDate.Date = en.Date;
            endTime.Time = en.TimeOfDay;
            deadlineDate.Date = dl.Date;
            limit.Text = existing.Limit.ToString();
            fee.Text = existing.Fee.ToString();
            volunteers.Text = existing.VolunteersNeeded.ToString();
        }

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24, Spacing = 10, MaximumWidthRequest = 460,
                Children =
                {
                    Theme.Text("Basic information", 18, true), title, description,
                    Theme.Text("Classification", 18, true), category, department, focal,
                    Theme.Text("Venue and schedule", 18, true), venue,
                    new HorizontalStackLayout { Spacing = 8, Children = { startDate, startTime } },
                    new HorizontalStackLayout { Spacing = 8, Children = { endDate, endTime } },
                    deadlineDate,
                    Theme.Text("Registration", 18, true), limit, fee, volunteers,
                    Theme.Action(edit == null ? "Create event" : "Save changes", Save)
                }
            }
        };
    }

    async Task Save()
    {
        var t = (title.Text ?? "").Trim();
        if (t.Length == 0) throw new Exception("Give the event a title.");
        DateTime Join(DatePicker d, TimePicker tp) =>
            DateTime.SpecifyKind((d.Date ?? DateTime.Today).Add(tp.Time ?? TimeSpan.Zero), DateTimeKind.Unspecified);
        var st = Join(startDate, startTime);
        var en = Join(endDate, endTime);
        var dl = DateTime.SpecifyKind((deadlineDate.Date ?? DateTime.Today).Add(new TimeSpan(23, 59, 0)), DateTimeKind.Unspecified);
        if (en <= st) throw new Exception("The end time must be after the start time.");
        int Num(Entry field, int fallback) =>
            int.TryParse((field.Text ?? "").Trim(), out var v) && v >= 0 ? v : fallback;
        decimal Money(Entry field) =>
            decimal.TryParse((field.Text ?? "").Trim(), out var v) && v >= 0 ? v : 0m;
        var cat = category.SelectedItem?.ToString() ?? "Seminars";
        var limitV = Math.Max(1, Num(limit, 100));
        var volV = Num(volunteers, 0);
        var feeV = Money(fee);
        if (edit == null)
            await Api.CreateEvent(t, cat, (department.Text ?? "").Trim(), (focal.Text ?? "").Trim(),
                (description.Text ?? "").Trim(), (venue.Text ?? "").Trim(), st, en, dl, limitV, volV, feeV);
        else
            await Api.EditEvent(edit.Id, t, cat, (department.Text ?? "").Trim(), (focal.Text ?? "").Trim(),
                (description.Text ?? "").Trim(), (venue.Text ?? "").Trim(), st, en, dl, limitV, volV, feeV);
        await DisplayAlertAsync("Saved",
            edit == null ? "Event created as a draft - submit it for approval when ready." : "Event updated.", "OK");
        await Navigation.PopAsync();
    }
}

/// <summary>People, check-ins and volunteer decisions for one event.</summary>
public class ParticipantsPage : ContentPage
{
    readonly int eventId;
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public ParticipantsPage(int id, string title)
    {
        eventId = id;
        Title = title;
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var d = await Api.EventDetails(eventId);
            var depts = (await Api.Departments()).ToDictionary(x => x.Id, x => x.Name);
            body.Add(Theme.Text($"{d.People.Count} people - {d.Present.Count} checked in - {d.Applications.Count} volunteer applications", 14, true));
            body.Add(Theme.Text("People", 20, true));
            if (d.People.Count == 0) body.Add(Theme.Text("Nobody yet - registrations, teams and volunteers appear here."));
            foreach (var person in d.People)
            {
                var here = d.Present.Contains(person.Id);
                body.Add(Theme.Text($"{person.Name} - {person.Email}", 15, true));
                if (here) body.Add(Theme.Text("Present", 13));
                else body.Add(Theme.Action("Mark present", async () =>
                {
                    await Api.MarkPresent(eventId, person.Id);
                    OnAppearing();
                }));
            }
            body.Add(Theme.Text("Volunteer applications", 20, true));
            if (d.Applications.Count == 0) body.Add(Theme.Text("No volunteer applications yet."));
            foreach (var app in d.Applications)
            {
                var who = d.People.Find(x => x.Id == app.UserId);
                var dept = depts.GetValueOrDefault(app.DepartmentId, "Department " + app.DepartmentId);
                body.Add(Theme.Text($"{(who == null ? "User " + app.UserId : who.Name)} - {dept} - {app.Status}", 15, true));
                if (app.Status == "Pending")
                {
                    body.Add(Theme.Action("Approve", async () =>
                    {
                        await Api.VolunteerDecide(eventId, app.Id, true);
                        OnAppearing();
                    }));
                    body.Add(Theme.Action("Reject", async () =>
                    {
                        await Api.VolunteerDecide(eventId, app.Id, false);
                        OnAppearing();
                    }));
                }
            }
        });
    }
}

/// <summary>Competitions of one event: list, add, delete - mirrors web tab.</summary>
public class CompetitionsPage : ContentPage
{
    readonly int eventId;
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public CompetitionsPage(int id, string title)
    {
        eventId = id;
        Title = title;
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem("Add", null, async () => await AddCompetition()));
    }

    async Task AddCompetition() => await Theme.Safe(this, async () =>
    {
        var title = await DisplayPromptAsync("New competition", "Title");
        if (string.IsNullOrWhiteSpace(title)) return;
        var min = await DisplayPromptAsync(title, "Minimum team members");
        if (!int.TryParse(min, out var minM) || minM < 1) throw new Exception("Minimum members must be a number of 1 or more.");
        var max = await DisplayPromptAsync(title, "Maximum team members");
        if (!int.TryParse(max, out var maxM) || maxM < minM) throw new Exception("Maximum must be a number at least as big as the minimum.");
        var fee = await DisplayPromptAsync(title, "Fee per person in Rs (0 for free)");
        if (!decimal.TryParse(fee ?? "0", out var feeV) || feeV < 0) throw new Exception("Fee must be a number.");
        var dateText = await DisplayPromptAsync(title, "Date (for example 15 Jan 2027)");
        if (!DateTime.TryParse(dateText, out var date)) throw new Exception("Enter a date the computer understands.");
        var dur = await DisplayPromptAsync(title, "Duration in minutes (60 is fine)");
        if (!int.TryParse(dur ?? "60", out var minutes) || minutes < 0) minutes = 60;
        await Api.AddCompetition(eventId, title.Trim(), minM, maxM, feeV,
            DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified), minutes);
        OnAppearing();
    });

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var d = await Api.EventDetails(eventId);
            if (d.Competitions.Count == 0) body.Add(Theme.Text("No competitions yet - add one for team events."));
            foreach (var c in d.Competitions)
            {
                body.Add(Theme.Text(c.Title, 16, true));
                body.Add(Theme.Text($"{c.MinMembers} to {c.MaxMembers} members, Rs. {c.FeePerPerson} each, {c.Date:dd MMMM yyyy}", 14));
                body.Add(Theme.Action("Delete competition", async () =>
                {
                    var ok = await DisplayAlertAsync("Delete " + c.Title + "?",
                        "The competition and its teams are removed.", "Delete", "Keep");
                    if (!ok) return;
                    await Api.DeleteCompetition(c.Id);
                    OnAppearing();
                }));
            }
        });
    }
}

/// <summary>Student roster: list plus enroll - mirrors the web Students tab.</summary>
public class StudentsPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public StudentsPage()
    {
        Title = "Students";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
        ToolbarItems.Add(new ToolbarItem("Enroll", null, async () => await Enroll()));
        ToolbarItems.Add(new ToolbarItem("Profile", null, async () => await Navigation.PushAsync(new ProfilePage())));
    }

    async Task Enroll() => await Theme.Safe(this, async () =>
    {
        var name = await DisplayPromptAsync("Enroll student", "Full name");
        if (string.IsNullOrWhiteSpace(name)) return;
        var email = await DisplayPromptAsync(name, "University email");
        if (string.IsNullOrWhiteSpace(email)) return;
        var regNo = await DisplayPromptAsync(name, "Registration number");
        if (string.IsNullOrWhiteSpace(regNo)) return;
        var password = await Api.EnrollStudent(name.Trim(), email.Trim().ToLower(), regNo.Trim());
        await DisplayAlertAsync("Student enrolled",
            $"{name}\nEmail: {email}\nGenerated password: {password}\n\nShare these with the student.", "OK");
        OnAppearing();
    });

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var list = await Api.Students();
            if (list.Count == 0) body.Add(Theme.Text("No students yet - enroll one or wait for sign-ups."));
            foreach (var student in list)
            {
                body.Add(Theme.Text($"{student.Name} - {student.Email}", 15, true));
                body.Add(Theme.Text($"Reg {student.RegNo} - {student.Status}", 13));
            }
        });
    }
}

/// <summary>Numbers at a glance - mirrors the web admin overview.</summary>
public class AdminOverviewPage : ContentPage
{
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 8 };

    public AdminOverviewPage()
    {
        Title = "Overview";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            body.Clear();
            var evs = await Api.AdminEvents();
            var published = evs.Count(x => x.Status == "Published");
            var pending = evs.Count(x => x.Status == "Submitted");
            var registered = evs.Sum(x => x.Registered);
            void Stat(string label, string value) => body.Add(new Border
            {
                Padding = 16, Margin = new Thickness(0, 4), StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 14 }, BackgroundColor = Colors.White,
                Content = new VerticalStackLayout
                {
                    Spacing = 4,
                    Children = { Theme.Text(value, 26, true), Theme.Text(label, 13) }
                }
            });
            Stat("Events", evs.Count.ToString());
            Stat("Published", published.ToString());
            Stat("Registrations", registered.ToString());
            Stat("Awaiting approval", pending.ToString());
            var next = evs.Where(x => x.Status == "Published").OrderBy(x => x.Start).Take(3).ToList();
            if (next.Count > 0)
            {
                body.Add(Theme.Text("Next up", 20, true));
                foreach (var e in next)
                    body.Add(Theme.Text($"{e.Start:dd MMM yyyy}: {e.Title} - {e.Registered} registered", 15));
            }
        });
    }
}

