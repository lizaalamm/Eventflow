using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
namespace EventFlow;

public class Organization { public int Id { get; set; } public string Name { get; set; } = ""; public bool IsApproved { get; set; } public string EmailDomain { get; set; } = ""; public string InviteCode { get; set; } = ""; [NotMapped] public int Students { get; set; } [NotMapped] public List<string> Admins { get; set; } = new(); }
public class User { public int Id { get; set; } public int? OrgId { get; set; } public string Name { get; set; } = ""; public string Email { get; set; } = ""; public string PasswordHash { get; set; } = ""; public string Role { get; set; } = "Student"; public string Department { get; set; } = ""; public string RegNo { get; set; } = ""; public string Program { get; set; } = ""; public string Status { get; set; } = "Approved"; public DateTime CreatedAt { get; set; } = DateTime.Now; public string RejectReason { get; set; } = ""; }
public class Event { public int Id { get; set; } public int OrgId { get; set; } public string Title { get; set; } = ""; public string Department { get; set; } = ""; public string FocalPerson { get; set; } = ""; public string Description { get; set; } = ""; public string Venue { get; set; } = ""; public DateTime Start { get; set; } public DateTime End { get; set; } public DateTime Deadline { get; set; } public int Limit { get; set; } public int VolunteersNeeded { get; set; } public string Status { get; set; } = "Draft"; public int CreatedBy { get; set; } public string Remarks { get; set; } = ""; public string Category { get; set; } = ""; public decimal Fee { get; set; } [NotMapped] public int Registered { get; set; } }
public class Competition { public int Id { get; set; } public int EventId { get; set; } public string Title { get; set; } = ""; public int MinMembers { get; set; } public int MaxMembers { get; set; } public decimal FeePerPerson { get; set; } public DateTime Date { get; set; } public int DurationMinutes { get; set; } }
public class Team { public int Id { get; set; } public int CompetitionId { get; set; } public int LeaderId { get; set; } public string Name { get; set; } = ""; public decimal Fee { get; set; } public bool IsPaid { get; set; } public string PaymentRef { get; set; } = ""; }
public class TeamMember { public int Id { get; set; } public int TeamId { get; set; } public int CompetitionId { get; set; } public int UserId { get; set; } }
public class Registration { public int Id { get; set; } public int EventId { get; set; } public int UserId { get; set; } public bool Cancelled { get; set; } }
public class Department { public int Id { get; set; } public string Name { get; set; } = ""; }
public class VolunteerApplication { public int Id { get; set; } public int EventId { get; set; } public int UserId { get; set; } public int DepartmentId { get; set; } public string Status { get; set; } = "Pending"; }
public class VolunteerAssignment { public int Id { get; set; } public int ApplicationId { get; set; } public int DepartmentId { get; set; } public string Responsibility { get; set; } = ""; }
public class Resource { public int Id { get; set; } public int EventId { get; set; } public string Name { get; set; } = ""; public int Quantity { get; set; } public decimal EstimatedCost { get; set; } public decimal ActualCost { get; set; } public bool IsAvailable { get; set; } }
public class EventBudget { public int Id { get; set; } public int EventId { get; set; } public string Item { get; set; } = ""; public decimal Estimated { get; set; } public decimal Actual { get; set; } }
public class Attendance { public int Id { get; set; } public int EventId { get; set; } public int UserId { get; set; } public DateTime MarkedAt { get; set; } }
public class Notification { public int Id { get; set; } public int UserId { get; set; } public string Message { get; set; } = ""; public DateTime CreatedAt { get; set; } = DateTime.Now; }

public class Db(DbContextOptions<Db> o) : DbContext(o)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<VolunteerApplication> VolunteerApplications => Set<VolunteerApplication>();
    public DbSet<VolunteerAssignment> VolunteerAssignments => Set<VolunteerAssignment>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<EventBudget> EventBudgets => Set<EventBudget>();
    public DbSet<Attendance> Attendance => Set<Attendance>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<decimal>().HavePrecision(12, 2);
        c.Properties<DateTime>().HaveColumnType("timestamp without time zone");
    }


    protected override void OnModelCreating(ModelBuilder m)
    {
        void Fk<TChild, TParent>(string key) where TChild : class where TParent : class =>
            m.Entity<TChild>().HasOne<TParent>().WithMany().HasForeignKey(key).OnDelete(DeleteBehavior.Restrict);
        Fk<User, Organization>("OrgId"); Fk<Event, Organization>("OrgId");
        Fk<Competition, Event>("EventId"); Fk<Team, Competition>("CompetitionId"); Fk<Team, User>("LeaderId");
        Fk<TeamMember, Team>("TeamId"); Fk<TeamMember, Competition>("CompetitionId"); Fk<TeamMember, User>("UserId");
        Fk<Registration, Event>("EventId"); Fk<Registration, User>("UserId");
        Fk<VolunteerApplication, Event>("EventId"); Fk<VolunteerApplication, User>("UserId"); Fk<VolunteerApplication, Department>("DepartmentId");
        Fk<VolunteerAssignment, VolunteerApplication>("ApplicationId"); Fk<VolunteerAssignment, Department>("DepartmentId");
        Fk<Resource, Event>("EventId"); Fk<EventBudget, Event>("EventId");
        Fk<Attendance, Event>("EventId"); Fk<Attendance, User>("UserId"); Fk<Notification, User>("UserId");

        m.Entity<User>().HasIndex(x => x.Email).IsUnique();
        m.Entity<Registration>().HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
        m.Entity<VolunteerApplication>().HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
        m.Entity<Attendance>().HasIndex(x => new { x.EventId, x.UserId }).IsUnique();
        m.Entity<TeamMember>().HasIndex(x => new { x.CompetitionId, x.UserId }).IsUnique();

        string[] d = ["Event Management", "Registration Desk", "Technical Support", "Media and Photography", "Hospitality", "Logistics"];
        m.Entity<Department>().HasData(d.Select((n, i) => new Department { Id = i + 1, Name = n }));
    }
}
