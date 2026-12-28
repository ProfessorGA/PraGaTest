using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Forge;

public class Member : IdentityUser
{
    public string Approval { get; set; } = "Pending Approval";
    public string ReviewNotes { get; set; } = "";
    public string Tier { get; set; } = "Free";
    public string Zone { get; set; } = "UTC";
    public string FullName { get; set; } = "";
    public DateTime? AcceptedAt
    {
        get; set;
    }
    public string? Draft
    {
        get; set;
    }
    public bool Demo
    {
        get; set;
    }
    public bool Suspended
    {
        get; set;
    }
    public DateTime Created { get; set; } = DateTime.UtcNow;
}
public abstract class Record
{
    public int Id
    {
        get; set;
    }
    public DateTime Created { get; set; } = DateTime.UtcNow;
}
public abstract class Owned : Record
{
    public string MemberId { get; set; } = "";
    [JsonIgnore]
    public Member? Member
    {
        get; set;
    }
}
public class Bio : Owned
{
    [MaxLength(90)] public string Name { get; set; } = "";
    public string Picture { get; set; } = "";
    public int? Age
    {
        get; set;
    }
    public string Country { get; set; } = "";
    public string Location { get; set; } = "";
    public string Language { get; set; } = "English";
    public string Employment { get; set; } = "Employed";
    public int IndustryId
    {
        get; set;
    }
    public int ProfessionId
    {
        get; set;
    }
    public int CurrentRoleId
    {
        get; set;
    }
    public double Years
    {
        get; set;
    }
    public double Relevant
    {
        get; set;
    }
    public string Education { get; set; } = "";
    public string Responsibilities { get; set; } = "";
    public string Projects { get; set; } = "";
    public bool Public
    {
        get; set;
    }
    public string Alias { get; set; } = "";
    public bool Consent
    {
        get; set;
    }
    public bool Reminders { get; set; } = true;
}
public class Entry : Record
{
    [MaxLength(30)] public string Kind { get; set; } = "";
    [MaxLength(110)] public string Name { get; set; } = "";
    public int? ParentId
    {
        get; set;
    }
    public bool Enabled { get; set; } = true;
    public string Details { get; set; } = "";
}
public class ClaimSkill : Owned
{
    public int SkillId
    {
        get; set;
    }
    public int Level
    {
        get; set;
    }
}
public class Goal : Owned
{
    public int RoleId
    {
        get; set;
    }
    public int LevelId
    {
        get; set;
    }
    public string Location { get; set; } = "";
    public int Days { get; set; } = 30;
    public int Minutes { get; set; } = 30;
    public bool Active { get; set; } = true;
}
public class Requirement : Record
{
    public int RoleId
    {
        get; set;
    }
    public int SkillId
    {
        get; set;
    }
    public int Importance
    {
        get; set;
    }
    public string Category { get; set; } = "Mandatory";
    public int? ResearchId
    {
        get; set;
    }
}
public class Research : Record
{
    public int GoalId
    {
        get; set;
    }
    public string Source { get; set; } = "";
    public string References { get; set; } = "[]";
}
public class Item : Record
{
    public string Family {get;set;} = "";
    public string Competency {get;set;} = "Knowledge";
    public int MinimumLevel {get;set;}
    public string Rubric {get;set;} = "";
    [MaxLength(450)]
    public string? OwnerId
    {
        get; set;
    }
    public int SkillId
    {
        get; set;
    }
    public string Format { get; set; } = "Single choice";
    public string Prompt { get; set; } = "";
    public string Answer { get; set; } = "";
    public string Options { get; set; } = "[]";
    public string Explanation { get; set; } = "";
    public string Source { get; set; } = "Editorial question bank";
    public string Difficulty { get; set; } = "Intermediate";
    public string Tests { get; set; } = "[]";
    public bool Enabled { get; set; } = true;
    public int Version { get; set; } = 1;
}
public class Attempt : Owned
{
    public string Algorithm {get;set;} = "legacy";
    public int? IndustryAtStart {get;set;}
    public int? ProfessionAtStart {get;set;}
    public string Benchmark {get;set;} = "";
    public string Result {get;set;} = "";
    public string Runtime {get;set;} = "";
    public int Correct {get;set;}
    public int Evaluated {get;set;}
    public int Skipped {get;set;}
    public int Pending {get;set;}
    public int GoalId
    {
        get; set;
    }
    [MaxLength(80)] public string Mode { get; set; } = "";
    [MaxLength(80)]
    public string? Period
    {
        get; set;
    }
    public int? ActivityId
    {
        get; set;
    }
    public int Limit
    {
        get; set;
    }
    public DateTime? Submitted
    {
        get; set;
    }
    public int Seconds
    {
        get; set;
    }
    public int Accuracy
    {
        get; set;
    }
    public int Practical
    {
        get; set;
    }
    public int Readiness
    {
        get; set;
    }
    public int Interview
    {
        get; set;
    }
    public int Consistency
    {
        get; set;
    }
    public int Xp
    {
        get; set;
    }
    public string Breakdown { get; set; } = "[]";
    [Timestamp]
    public uint Version
    {
        get; set;
    }
}
public class Response : Record
{
    public string Basis {get;set;} = "Legacy";
    [JsonIgnore] public string Snapshot {get;set;} = "";
    public int AttemptId
    {
        get; set;
    }
    [JsonIgnore]
    public Attempt? Attempt
    {
        get; set;
    }
    public int ItemId
    {
        get; set;
    }
    public Item Question { get; set; } = null!;
    public string Value { get; set; } = "";
    public bool Flag
    {
        get; set;
    }
    public int Score
    {
        get; set;
    }
    public string Feedback { get; set; } = "";
}
public class Evidence : Record
{
    public int AttemptId
    {
        get; set;
    }
    public int SkillId
    {
        get; set;
    }
    public int Score
    {
        get; set;
    }
    public int Previous
    {
        get; set;
    }
}
public class Activity : Record
{
    public int GoalId
    {
        get; set;
    }
    public int Cycle { get; set; } = 1;
    public int Day
    {
        get; set;
    }
    public int SkillId
    {
        get; set;
    }
    public string Title { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Kind { get; set; } = "";
    public int Minutes
    {
        get; set;
    }
    public DateTime? Done
    {
        get; set;
    }
}
public class Pin : Owned
{
    public int EntryId
    {
        get; set;
    }
}
public class Notice : Owned
{
    public string Title { get; set; } = "";
    public string Route { get; set; } = "";
    public bool Seen
    {
        get; set;
    }
}
public class Award : Owned
{
    public int BadgeId
    {
        get; set;
    }
}
public class Feedback : Owned
{
    public int ItemId
    {
        get; set;
    }
    public string Note { get; set; } = ""; public bool Closed
    {
        get; set;
    }
}
public class Audit : Record
{
    public string Actor { get; set; } = ""; public string Action { get; set; } = "";
}
public class Generation : Record
{
    [MaxLength(90)] public string Hash { get; set; } = "";
    public string Task { get; set; } = "";
    public string Model { get; set; } = "";
    public string Result { get; set; } = "";
    public int Tokens
    {
        get; set;
    }
    public double Cost
    {
        get; set;
    }
    public bool Success
    {
        get; set;
    }
}
public class Rules
{
    public int WindowDays {get;set;}=90;
    public int RequiredTasks {get;set;}=5;
    public int ExpertTasks {get;set;}=10;
    public int RetentionDays {get;set;}=7;
    public int RequiredCoverage {get;set;}=80;
    public int[] Bands { get; set; } = [90, 75, 60, 40];
    public string[] Languages { get; set; } = ["English", "Malayalam", "Hindi", "Tamil"];
    public int IdleMinutes { get; set; } = 5;
    public int TokensPerDay { get; set; } = 200000;
    public int Daily { get; set; } = 3;
    public int Knowledge { get; set; } = 15;
    public int Scenarios { get; set; } = 5;
    public int Practical { get; set; } = 1;
    public int[] Weights { get; set; } = [30, 25, 15, 15, 10, 5];
    public int[] Rubric { get; set; } = [30, 15, 15, 10, 10, 10, 10];
    public int XpCap { get; set; } = 180;
    public bool Rankings { get; set; } = true;
    public int Tasks { get; set; } = 4;
    public int RefreshHours { get; set; } = 24;
    public string Model { get; set; } = "gpt-4.1-mini";
    public bool Ai { get; set; } = true;
    public bool Market { get; set; } = true;
}
public static class Codec
{
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    public static string Json(this object value) => JsonSerializer.Serialize(value, Web);
    public static T As<T>(this string value) => JsonSerializer.Deserialize<T>(value, Web)!;
    public static int Round(this double n) => (int)Math.Round(n, MidpointRounding.AwayFromZero);
}
public class Db(DbContextOptions<Db> options) : IdentityDbContext<Member>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<Work> Work => Set<Work>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<StudyFile> Files => Set<StudyFile>();
    public DbSet<Credential> Certificates => Set<Credential>();
    public DbSet<MatchRoom> Rooms => Set<MatchRoom>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Play> Plays => Set<Play>();
    public DbSet<Login> Logins => Set<Login>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Points> Ledger => Set<Points>();
    public DbSet<Entry> Catalog => Set<Entry>();
    public DbSet<Bio> Profiles => Set<Bio>();
    public DbSet<ClaimSkill> Claims => Set<ClaimSkill>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<Requirement> Requirements => Set<Requirement>();
    public DbSet<Research> MarketHistory => Set<Research>();
    public DbSet<Item> Questions => Set<Item>();
    public DbSet<Attempt> Sessions => Set<Attempt>();
    public DbSet<Response> Answers => Set<Response>();
    public DbSet<Evidence> Scores => Set<Evidence>();
    public DbSet<Activity> Roadmap => Set<Activity>();
    public DbSet<Notice> Notifications => Set<Notice>();
    public DbSet<Pin> Bookmarks => Set<Pin>();
    public DbSet<Award> Awards => Set<Award>();
    public DbSet<Feedback> Reports => Set<Feedback>();
    public DbSet<Audit> Logs => Set<Audit>();
    public DbSet<Generation> Usage => Set<Generation>();
    public async Task<Rules> Config(int? role = null)
    {
        var settings = await Catalog.AsNoTracking().Where(e => e.Kind == "Settings").ToListAsync();
        var rules = settings.FirstOrDefault(e => e.ParentId == null)?.Details.As<Rules>() ?? new();
        if (role != null && settings.Find(e => e.ParentId == role) is Entry row)
            rules.Weights = row.Details.As<Rules>().Weights;
        return rules;
    }
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Work>().HasIndex(x=>new {x.MemberId,x.Token}).IsUnique();
        b.Entity<Publication>().HasIndex(x=>x.Key).IsUnique();
        b.Entity<StudyFile>().HasIndex(x => new { x.MemberId, x.Kind, x.Key }).IsUnique();
        b.Entity<Credential>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Credential>().HasIndex(x => new { x.MemberId, x.Title }).IsUnique();
        b.Entity<MatchRoom>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Player>().HasIndex(x => new { x.MemberId, x.RoomId }).IsUnique();
        b.Entity<Play>().HasIndex(x => new { x.MemberId, x.RoomId, x.Number }).IsUnique();
        b.Entity<Player>().HasOne<MatchRoom>().WithMany().HasForeignKey(x => x.RoomId);
        b.Entity<Play>().HasOne<MatchRoom>().WithMany().HasForeignKey(x => x.RoomId);
        b.Entity<Login>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<Login>().HasIndex(x => new { x.MemberId, x.Expires, x.Revoked });
        b.Entity<Visit>().HasIndex(x => new { x.MemberId, x.Created });
        b.Entity<Points>().HasIndex(x => new { x.MemberId, x.Source }).IsUnique();
        b.Entity<Points>().HasIndex(x => new { x.MemberId, x.Created });
        b.Entity<Attempt>().Property(s => s.Version).IsRowVersion();
        b.Entity<Member>().HasIndex(x => x.NormalizedEmail).IsUnique();
        b.Entity<Attempt>().HasIndex(x => new { x.GoalId, x.Submitted });
        b.Entity<Requirement>().HasIndex(x => new { x.RoleId, x.SkillId }).IsUnique().HasFilter("\"ResearchId\" IS NULL");
        b.Entity<Entry>().HasIndex(x => new { x.Kind, x.Name }).IsUnique();
        b.Entity<Entry>().HasOne<Entry>().WithMany().HasForeignKey(x => x.ParentId);
        b.Entity<Bio>().HasIndex(x => x.MemberId).IsUnique();
        b.Entity<ClaimSkill>().HasIndex(x => new { x.MemberId, x.SkillId }).IsUnique();
        b.Entity<Goal>().HasIndex(x => x.MemberId).IsUnique().HasFilter("\"Active\" = true");
        b.Entity<Requirement>().HasIndex(x => new { x.RoleId, x.SkillId, x.ResearchId }).IsUnique().HasFilter(null);
        b.Entity<Research>().HasOne<Goal>().WithMany().HasForeignKey(x => x.GoalId);
        b.Entity<Requirement>().HasOne<Research>().WithMany().HasForeignKey(x => x.ResearchId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Attempt>().HasOne<Goal>().WithMany().HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Attempt>().HasIndex(x => new { x.MemberId, x.Submitted });
        b.Entity<Attempt>().HasIndex(x => new { x.MemberId, x.Period }).IsUnique();
        b.Entity<Response>().HasIndex(x => new { x.AttemptId, x.ItemId }).IsUnique();
        b.Entity<Response>().HasOne(x => x.Question).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Evidence>().HasOne<Attempt>().WithMany().HasForeignKey(x => x.AttemptId);
        b.Entity<Evidence>().HasIndex(x => new { x.AttemptId, x.SkillId }).IsUnique();
        b.Entity<Activity>().HasOne<Goal>().WithMany().HasForeignKey(x => x.GoalId);
        b.Entity<Activity>().HasIndex(x => new { x.GoalId, x.Cycle, x.Day, x.Kind }).IsUnique();
        b.Entity<Item>().HasIndex(x => new { x.OwnerId, x.SkillId, x.Enabled });
        b.Entity<Item>().HasOne<Member>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Pin>().HasIndex(x => new { x.MemberId, x.EntryId }).IsUnique();
        b.Entity<Award>().HasIndex(x => new { x.MemberId, x.BadgeId }).IsUnique();
        b.Entity<Feedback>().HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId);
        b.Entity<Generation>().HasIndex(x => new { x.Hash, x.Created });
        foreach (var (type, fields) in new (Type, string)[]{
            (typeof(Bio),"IndustryId ProfessionId CurrentRoleId"),(typeof(ClaimSkill),"SkillId"),(typeof(Goal),"RoleId LevelId"),
            (typeof(Requirement),"RoleId SkillId"),(typeof(Item),"SkillId"),(typeof(Evidence),"SkillId"),(typeof(Activity),"SkillId"),
            (typeof(Pin),"EntryId"),(typeof(Award),"BadgeId")})
            foreach (var field in fields.Split(' '))
                b.Entity(type).HasOne(typeof(Entry)).WithMany().HasForeignKey(field).OnDelete(DeleteBehavior.Restrict);
    }
}

public class Login : Owned
{
    public Guid Reference { get; set; } = Guid.NewGuid();
    public DateTime Expires
    {
        get; set;
    }
    public DateTime? Revoked
    {
        get; set;
    }
    public DateTime LastActive { get; set; } = DateTime.UtcNow;
    public string Module { get; set; } = "login";
    public string Address { get; set; } = "Unknown";
    public string Device { get; set; } = "{}";
}
public class Visit : Owned
{
    public string Event { get; set; } = "";
    public string Address { get; set; } = "Unknown";
}
public class Points : Owned
{
    public string Source { get; set; } = "";
    public string Type { get; set; } = "";
    public int Amount
    {
        get; set;
    }
}

public class Work : Owned
{
 public Guid Token {get;set;}
 public string Stage {get;set;}="";
 public int Done {get;set;}
 public int Total {get;set;}
 public string Status {get;set;}="Running";
 public string Scope {get;set;}="";
 public int? Target {get;set;}
 public DateTime Updated {get;set;}=DateTime.UtcNow;
}
public class Publication : Record
{
 public string Key {get;set;}="";
 public string Status {get;set;}="";
 public string Data {get;set;}="";
 public DateTime Updated {get;set;}=DateTime.UtcNow;
}
public class StudyFile : Owned
{
    public string Kind { get; set; } = "";
    public string Key { get; set; } = "";
    public string Data { get; set; } = "{}";
    public DateTime Updated { get; set; } = DateTime.UtcNow;
}
public class Credential : Owned
{
    public Guid Code { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Result { get; set; } = "";
    public string Learner { get; set; } = "";
    public bool Revoked
    {
        get; set;
    }
}
public class MatchRoom : Owned
{
    public string Code { get; set; } = "";
    public string Topic { get; set; } = "";
    public int Capacity
    {
        get; set;
    }
    public int Seconds
    {
        get; set;
    }
    public int[] Items { get; set; } = [];
    public DateTime? Start
    {
        get; set;
    }
    public bool Closed
    {
        get; set;
    }
}
public class Player : Owned
{
    public int RoomId
    {
        get; set;
    }
    public string Alias { get; set; } = "";
}
public class Play : Owned
{
    public int RoomId
    {
        get; set;
    }
    public int Number
    {
        get; set;
    }
    public bool Correct
    {
        get; set;
    }
}
