using System.Net.Http.Json;

namespace EventFlow.Mobile;

public record AdminEvent(int Id, string Title, string Status, string Remarks);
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
        ToolbarItems.Add(new ToolbarItem("Requests", null, async () => await Navigation.PushAsync(new AccessRequestsPage())));
        ToolbarItems.Add(new ToolbarItem("Enroll", null, async () => await EnrollStudent()));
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
                body.Add(Theme.Text($"{u.Name} - {u.Email} - {u.Role} - {u.Status}{(u.University == "" ? "" : " - " + u.University)}", 15));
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
