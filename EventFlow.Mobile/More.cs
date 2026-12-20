using System.Net.Http.Json;

namespace EventFlow.Mobile;

public record Dept(int Id, string Name);
public record Comp(int Id, string Title, int MinMembers, int MaxMembers, decimal FeePerPerson, DateTime Date);
public record VolunteerRequest(int EventId, int DepartmentId, string Status);
public record TeamInfo(int Id, string Name, int EventId, decimal Fee, bool IsPaid, string PaymentRef, bool IsLeader);
public record Duty(int EventId, int DepartmentId, string Responsibility);
public record Visit(int EventId, DateTime MarkedAt);
public record Note(string Message, DateTime CreatedAt);
public record Activity(List<Reg> Registrations, List<VolunteerRequest> Applications, List<Duty> Duties, List<Visit> Attendance, List<Note> Notifications, int UserId, List<TeamInfo> Teams);

public static partial class Api
{
    public static async Task<List<Dept>> Departments() => (await Http.GetFromJsonAsync<List<Dept>>("departments", Json))!;
    public static async Task<List<Comp>> Competitions(int id) => (await Http.GetFromJsonAsync<List<Comp>>($"events/{id}/competitions", Json))!;
    public static async Task<Activity> Mine() => (await Http.GetFromJsonAsync<Activity>("me", Json))!;
    public static async Task Volunteer(int id, int departmentId) =>
        await Check(await Http.PostAsJsonAsync($"events/{id}/volunteer", new { departmentId }));
    public static async Task PayTeam(int id, string reference) =>
        await Check(await Http.PostAsJsonAsync($"teams/{id}/payment", new { reference }));
    public static async Task JoinTeam(int id, string name, List<string> memberEmails) =>
        await Check(await Http.PostAsJsonAsync($"competitions/{id}/teams", new { name, memberEmails }));
}

public class JoinPage : ContentPage
{
    readonly EventItem item;
    readonly VerticalStackLayout body = new() { Padding = 24, Spacing = 10 };

    public JoinPage(EventItem e)
    {
        item = e;
        Title = "Take part";
        BackgroundColor = Theme.Paper;
        Content = new ScrollView { Content = body };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            var departments = await Api.Departments();
            var competitions = await Api.Competitions(item.Id);
            body.Clear();
            var picker = new Picker { Title = "Choose a department", ItemsSource = departments, ItemDisplayBinding = new Binding("Name"), TextColor = Theme.Ink };
            body.Add(Theme.Text("Volunteer", 20, true));
            body.Add(picker);
            body.Add(Theme.Action("Apply", async () =>
            {
                if (picker.SelectedItem is not Dept d) throw new Exception("Choose a department first.");
                await Api.Volunteer(item.Id, d.Id);
                await DisplayAlertAsync("Application sent", "Track it under My activity.", "OK");
            }));
            foreach (var c in competitions)
            {
                var team = Theme.Input("Team name");
                var emails = Theme.Input("Other members' emails, separated by commas");
                body.Add(Theme.Text(c.Title, 20, true));
                body.Add(Theme.Text($"{c.MinMembers} to {c.MaxMembers} members, Rs. {c.FeePerPerson} each, {c.Date:dd MMMM}"));
                body.Add(team);
                body.Add(emails);
                body.Add(Theme.Action("Register team", async () =>
                {
                    if (string.IsNullOrWhiteSpace(team.Text)) throw new Exception("Enter a team name.");
                    await Api.JoinTeam(c.Id, team.Text, (emails.Text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList());
                    await DisplayAlertAsync("Team registered", "Pay the fee to the organizer.", "OK");
                }));
            }
        });
    }
}

public class MinePage : ContentPage
{
    public MinePage()
    {
        Title = "My activity";
        BackgroundColor = Theme.Paper;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Theme.Safe(this, async () =>
        {
            var mine = await Api.Mine();
            var events = (await Api.Events()).ToDictionary(e => e.Id, e => e.Title);
            var depts = (await Api.Departments()).ToDictionary(d => d.Id, d => d.Name);
            string Name(int id) => events.GetValueOrDefault(id, $"Event {id}");
            var body = new VerticalStackLayout { Padding = 24, Spacing = 8 };
            void Section(string title, IEnumerable<string> lines)
            {
                body.Add(Theme.Text(title, 20, true));
                foreach (var line in lines.DefaultIfEmpty("Nothing yet")) body.Add(Theme.Text(line));
            }
            Section("Notifications", mine.Notifications.Select(n => $"{n.CreatedAt:dd MMM}: {n.Message}"));
            Section("Registrations and check in codes", mine.Registrations.Where(r => !r.Cancelled).Select(r => $"{Name(r.EventId)}: show code EF-{r.EventId}-{mine.UserId} at the entrance"));
            body.Add(Theme.Text("My teams", 20, true));
            foreach (var t in mine.Teams)
            {
                var state = t.IsPaid ? "paid" : string.IsNullOrEmpty(t.PaymentRef) ? "payment needed" : "waiting for verification";
                body.Add(Theme.Text($"{t.Name} ({Name(t.EventId)}): Rs. {t.Fee}, {state}. Check in code EF-{t.EventId}-{mine.UserId}"));
                if (t.IsLeader && !t.IsPaid)
                {
                    var reference = Theme.Input("Payment reference or transaction ID");
                    body.Add(reference);
                    body.Add(Theme.Action("Send payment reference", async () =>
                    {
                        await Api.PayTeam(t.Id, reference.Text ?? "");
                        await DisplayAlertAsync("Sent", "The organizer will verify it.", "OK");
                    }));
                }
            }
            if (mine.Teams.Count == 0) body.Add(Theme.Text("Nothing yet"));
            Section("Volunteer applications", mine.Applications.Select(a => $"{Name(a.EventId)}: {a.Status}"));
            Section("My duties", mine.Duties.Select(d => $"{Name(d.EventId)}, {depts[d.DepartmentId]}: {d.Responsibility}"));
            Section("Attendance", mine.Attendance.Select(v => $"{Name(v.EventId)}: present on {v.MarkedAt:dd MMM}"));
            Content = new ScrollView { Content = body };
        });
    }
}
