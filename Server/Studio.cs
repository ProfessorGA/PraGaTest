using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using static Forge.Access;
namespace Forge;

public record DocumentEdit(string Kind, string Key, JsonElement Data, bool Delete = false);
public record PromptRequest(string Kind, string Text, string Language = "English");
public record Guidance(string Summary, string[] Suggestions, string[] Questions, string? FollowUp = null, int? Score = null, string? Revision = null);
public record RunRequest(string Language, string Code, string Input = "", string Expected = "");
public static class Studio
{
    public static readonly Dictionary<string, string> Tasks = new()
    {
        ["Career"] = "Compare the supplied candidate roles against the demonstrated evidence, current role, practical performance and interests. Use only supplied roles and market data. Never invent wages, employer facts or predictions.",
        ["Job"] = "Extract the explicitly required, preferred and missing skills, experience, duties, qualifications and interview topics. Cite exact phrases from the posting. Propose a practical exercise.",
        ["Company"] = "Design technical, behavioral, system design, scenario and HR practice for the supplied job. Do not claim actual company questions or unverified company facts.",
        ["Interview"] = "Evaluate only the last response in the context of this simulated interview. Explain a better approach. Give one specific followUp based on the response and a score from 0 to 100. Never predict hiring decisions.",
        ["Resume"] = "Improve the summary and experience and project descriptions. Put the revised text in revision. Only restate supplied facts. Do not invent achievements, metrics, roles or qualifications.",
        ["English"] = "Coach workplace writing for clarity. Respect regional English. Put a corrected version in revision. Explain grammar, vocabulary, tone and structure with examples.",
        ["Translate"] = "Translate all supplied material to the specified language in revision. Preserve names, technical terms, formatting and code. Do not solve questions or add information.",
        ["Flashcard"] = "Generate one concise question and answer from the note. Put the question in summary and answer in revision. Avoid unsupported details.",
        ["Code"] = "Review the program as text. Identify correctness issues and time and space complexity. Suggest a test and a refactoring. Never claim the code ran."
    };
    public static readonly string[] Kinds = ["Note", "Card", "Job", "Company", "Interview", "English", "Resume", "Saved", "Preferences", "Schedule", "Interest", "Install", "Bookmark", "Program", "Career", "Translation", "Subscription"];
    public static async Task Allow(Db db, string id, string kind)
    {
        var tier = await db.Users.Where(m => m.Id == id).Select(m => m.Tier).SingleAsync();
        Check(!(await Platform.Policy(db)).For(tier).Features.Contains(kind), "This module is disabled by the plan administrator.");
    }
    public static Dictionary<string, int> Languages(IConfiguration cfg)
    {
        var langs = new Dictionary<string, int> { { "C#", 51 }, { "Python", 71 }, { "JavaScript", 63 }, { "TypeScript", 74 }, { "Java", 62 }, { "SQL", 82 }, { "C++", 54 } };
        foreach (var entry in cfg.GetSection("Judge:Languages").GetChildren())
        if (int.TryParse(entry.Value, out int number) && number > 0)
            langs[entry.Key] = number;
        return langs;
    }
    public static void Routes(RouteGroupBuilder api)
    {
        api.MapGet("/studio", async (Db db, ClaimsPrincipal user, IConfiguration cfg) =>
        {
            var id = user.Uid();
            var files = await db.Files.AsNoTracking().Where(x => x.MemberId == id && x.Kind != "Recovery" && x.Kind != "Subscription").OrderByDescending(x => x.Updated).ToListAsync();
            var ledger = await db.Ledger.Where(x => x.MemberId == id).OrderByDescending(x => x.Id).ToListAsync();
            var earned = await db.Sessions.Where(x => x.MemberId == id).SumAsync(x => x.Xp);
            var certs = await db.Certificates.Where(x => x.MemberId == id && !x.Revoked).ToListAsync();
            return new
            {
                files,
                ledger,
                earned,
                balance = earned + ledger.Where(x => x.Amount < 0).Sum(x => x.Amount),
                certs,
                languages = Languages(cfg).Keys,
                pushKey = cfg["Push:PublicKey"]
            };
        });
        api.MapPost("/file", async (DocumentEdit d, Db db, ClaimsPrincipal user) =>
        {
            var id = user.Uid();
            Check(Kinds.Contains(d.Kind) && d.Key.Length is > 0 and <= 80 && d.Data.ValueKind == JsonValueKind.Object && d.Data.GetRawText().Length <= (d.Kind=="Resume"?330000:65000), "Review the content and size.");
            if (!d.Delete)
            {
                await Allow(db, id, d.Kind);
                if (d.Kind == "Subscription")
                    Check(d.Key == "main" && Reminders.Subscription(d.Data), "Unsupported push provider.");
                if (d.Kind == "Preferences")
                    Check(d.Key == "main", "Use the primary preferences record.");
            }
            var row = await db.Files.SingleOrDefaultAsync(x => x.MemberId == id && x.Kind == d.Kind && x.Key == d.Key);
            if (d.Delete)
            {
                if (row != null)
                    db.Remove(row);
            }
            else
            {
                if (row == null)
                {
                    Check(await db.Files.CountAsync(x => x.MemberId == id) < 1200, "Remove some older items before adding more.");
                    row = new()
                    {
                        MemberId = id,
                        Kind = d.Kind,
                        Key = d.Key
                    };
                    db.Add(row);
                }
                row.Data = d.Data.GetRawText();
                row.Updated = DateTime.UtcNow;
            }
            await db.SaveChangesAsync();
        });
        api.MapPost("/coach", async (PromptRequest p, Db db, Mentor ai, ClaimsPrincipal actor, Study study) =>
        {
            var id = actor.Uid();
            Check(Tasks.ContainsKey(p.Kind) && p.Text.Length is > 0 and <= 18000 && p.Language.Length <= 50, "Select a learning task and enter text.");
            var m = await db.Users.SingleAsync(x => x.Id == id);
            var profile = await db.Profiles.SingleAsync(x => x.MemberId == id);
            Check(profile.Consent && !m.Demo, "Enable external analysis in Settings before requesting AI support.");
            Check(ai.Available && (await db.Config()).Ai, "AI service unavailable. Saved work is still accessible.");
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({id}))");
            var policy = (await Platform.Policy(db)).For(m.Tier);
            Check(!policy.Features.Contains(p.Kind) && await db.Visits.CountAsync(x => x.MemberId == id && x.Event.StartsWith("Coach ") && x.Created >= DateTime.UtcNow.Date) < policy.Limit, "This coaching request exceeds your plan permissions or daily budget.");
            var goal = await db.Goals.SingleAsync(g => g.MemberId == id && g.Active);
            var skills = await study.Skills(goal);
            var role = await db.Catalog.Where(e => e.Id == goal.RoleId).Select(e => e.Name).SingleAsync();
            db.Add(new Visit { MemberId = id, Event = "Coach " + p.Kind });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            var output = await ai.Coach(Tasks[p.Kind], new
            {
                p.Text,
                p.Language,
                role,
                profile.Years,
                skills = skills.Select(x => new { x.Name, x.Score, x.Change })
            });
            return output ?? throw new InvalidInput("The AI provider returned no validated response.");
        }).RequireRateLimiting("generate");
        api.MapPost("/posting", async (Message input, IHttpClientFactory factory) =>
        {
            Check(Uri.TryCreate(input.Title, UriKind.Absolute, out var u) && u.Scheme == "https" && u.Port == 443 && u.UserInfo == "" && u.AbsolutePath.Length < 500 && new[] { "jobs.lever.co", "boards.greenhouse.io", "job-boards.greenhouse.io", "jobs.ashbyhq.com", "jobs.smartrecruiters.com" }.Contains(u.Host), "Use a public Lever, Greenhouse, Ashby or SmartRecruiters job link, or paste its text.");
            try
            {
                using var client = factory.CreateClient("external");
                using var response = await client.GetAsync(u);
                Check(response.IsSuccessStatusCode, "Posting unavailable. Paste the text instead.");
                var html = await response.Content.ReadAsStringAsync();
                var plain = Regex.Replace(html, @"<(script|style)\b[^>]*>.*?</\1>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(1));
                plain = System.Net.WebUtility.HtmlDecode(Regex.Replace(plain, "<[^>]+>", " ", RegexOptions.NonBacktracking));
                plain = Regex.Replace(plain, @"\s+", " ").Trim();
                Check(plain.Length >= 120, "This posting needs a browser. Paste its text instead.");
                return new
                {
                    text = plain[..Math.Min(16000, plain.Length)]
                };
            }
            catch { throw new InvalidInput("Unable to import this posting. Paste its text instead."); }
        }).RequireRateLimiting("generate");
        api.MapPost("/compile", async (RunRequest r, IConfiguration cfg, Db db, IHttpClientFactory factory, ClaimsPrincipal actor) =>
        {
            await Allow(db, actor.Uid(), "Code");
            Check(await db.Profiles.AnyAsync(x => x.MemberId == actor.Uid() && x.Consent), "Enable external processing before submitting code.");
            Check(r.Code.Length is > 0 and < 16000 && r.Input.Length <= 3000 && r.Expected.Length <= 3000 && Languages(cfg).ContainsKey(r.Language), "Invalid code or language.");
            Check(cfg["Judge:Url"]?.StartsWith("https://") == true, "Isolated execution is unavailable. Your code has not run.");
            using var http = factory.CreateClient("external");
            if (cfg["Judge:Token"] is string token)
                http.DefaultRequestHeaders.Add("X-Auth-Token", token);
            using var response = await http.PostAsJsonAsync(cfg["Judge:Url"]!.TrimEnd('/') + "/submissions?wait=true", new
            {
                source_code = r.Code,
                language_id = Languages(cfg)[r.Language],
                stdin = r.Input,
                expected_output = r.Expected,
                cpu_time_limit = 2,
                wall_time_limit = 5,
                memory_limit = 128000,
                max_file_size = 512,
                enable_network = false
            });
            Check(response.IsSuccessStatusCode, "Execution service unavailable.");
            var result = await response.Content.ReadFromJsonAsync<JsonElement>();
            string Field(string k) => result.TryGetProperty(k, out var v) ? v.ToString() : "";
            return new
            {
                status = Field("status"),
                output = Field("stdout"),
                error = Field("stderr") + Field("compile_output"),
                time = Field("time"),
                memory = Field("memory")
            };
        }).RequireRateLimiting("generate");
    }
}
