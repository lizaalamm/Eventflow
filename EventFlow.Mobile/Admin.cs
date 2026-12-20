using System.Net.Http.Json;

namespace EventFlow.Mobile;

public record AdminEvent(int Id, string Title, string Status, string Remarks);
public record Org(int Id, string Name, bool IsApproved, string InviteCode);
public record TeamRow(int Id, string Name, decimal Fee, bool IsPaid, string PaymentRef);

public static partial class Api
{
    public static string Role { get; private set; } = "";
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
