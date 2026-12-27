using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using static Forge.Access;
namespace Forge;

public record Start(string Mode, int Count = 10, int SkillId = 0, string Topic = "", string Difficulty = "Adaptive", string Format = "Mixed", bool Timed = false, int? ActivityId = null);
public record Save(int Id, string Value, bool Flag);
public record Skill(int Id, string Name, int Importance, string Category, int? Score, int? Level, int Change, double Priority);
public static class Scoring
{
    public static int Weighted(int[] values, int[] weights) => (values.Zip(weights, (a, b) => a * b).Sum() / 100d).Round();
    public static int Streak(IEnumerable<DateTime> times, string zone = "UTC")
    {
        var dates = times.Select(x => Platform.Date(x, zone)).ToHashSet();
        var date = Platform.Date(DateTime.UtcNow, zone);
        if (!dates.Contains(date))
            date = date.AddDays(-1);
        int count = 0;
        while (dates.Contains(date.AddDays(-count)))
            count++;
        return count;
    }
    public static int Avg(IEnumerable<int> values, int fallback = 0) => values.DefaultIfEmpty(fallback).Average().Round();
    public static int GradeChoice(string answer, string key) => answer.Split('|').Order().SequenceEqual(key.Split('|').Order()) ? 100 : 0;
    public static int Rubric(string value, string key)
    {
        var words = key.Split('|', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
            return 0;
        var clean = value.Replace(",", "");
        return (100d * words.Count(w => clean.Contains(w, StringComparison.OrdinalIgnoreCase)) / words.Length).Round();
    }
}
public class Study(Db db, Mentor ai)
{
    public static readonly string[] Formats = ["Single choice", "Multiple select", "True or false", "Written", "Scenario", "Logical reasoning", "Problem solving", "Practical", "Coding"];
    public static bool Choice(string type) => Array.IndexOf(Formats, type) is >= 0 and < 3;
    public static string Keywords(string text) => string.Join('|', Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\d+#]+").Select(m => m.Value).Where(w => w.Length > 3 && !"this that with from when your they have should what while would".Contains(w)).Distinct().Take(5));
    public static string Period(string mode) => mode == "Daily challenge" ? "D" + DateTime.UtcNow.ToString("yyyyMMdd") : mode == "Weekly assessment" ? "W" + DateTime.UtcNow.Date.AddDays(-(((int)DateTime.UtcNow.DayOfWeek + 6) % 7)).ToString("yyyyMMdd") : "";
    public async Task<List<Skill>> Skills(Goal g)
    {
        var research = await db.MarketHistory.Where(r => r.GoalId == g.Id).OrderByDescending(r => r.Id).FirstOrDefaultAsync();
        var req = await db.Requirements.Where(r => r.RoleId == g.RoleId && r.ResearchId == (research == null ? (int?)null : research.Id)).OrderByDescending(x => x.Importance).ToListAsync();
        var skills = await db.Catalog.Where(e => e.Kind == "Skill" && e.Enabled).ToDictionaryAsync(e => e.Id);
        var claims = await db.Claims.Where(x => x.MemberId == g.MemberId).ToDictionaryAsync(x => x.SkillId);
        if (req.Count == 0)
            req = claims.Keys.Concat(skills.Values.Where(s => s.Name == "Communication").Select(s => s.Id)).Distinct().Select(k => new Requirement { SkillId = k, Importance = 70, Category = "Suggested" }).ToList();
        var evidence = await (from s in db.Scores join a in db.Sessions on s.AttemptId equals a.Id where a.GoalId == g.Id orderby s.Id descending select new { s, a.Seconds }).ToListAsync();
        return req.Where(r => skills.ContainsKey(r.SkillId)).Select(r =>
        {
            var records = evidence.Where(e => e.s.SkillId == r.SkillId).ToList();
            var last = records.FirstOrDefault()?.s;
            int? level = claims.GetValueOrDefault(r.SkillId)?.Level;
            var priority = (100 - (last?.Score ?? (level ?? 0) * 10)) * r.Importance / 100d + records.Take(4).Count(e => e.s.Score < 60) * 3 + Math.Min(14, (DateTime.UtcNow - (last?.Created ?? DateTime.UtcNow)).TotalDays) + Math.Min(10, (records.FirstOrDefault()?.Seconds ?? 0) / 180);
            return new Skill(r.SkillId, skills[r.SkillId].Name, r.Importance, r.Category, last?.Score, level, last == null ? 0 : last.Score - last.Previous, priority);
        }).ToList();
    }
    public async Task<List<Activity>> Plan(Goal g, List<Skill> skills, bool renew = false, bool adapt = false)
    {
        var cycle = await db.Roadmap.Where(x => x.GoalId == g.Id).MaxAsync(x => (int?)x.Cycle) ?? 1;
        var plan = await db.Roadmap.Where(x => x.GoalId == g.Id && x.Cycle == cycle).OrderBy(x => x.Id).ToListAsync();
        if (renew && plan.Count > 0 && plan.All(x => x.Done != null))
        {
            cycle++;
            plan = [];
        }
        if (skills.Count == 0 || plan.Count > 0 && !adapt)
            return plan;
        var ranked = skills.OrderByDescending(x => x.Priority).ToList();
        var rules = await db.Config();
        var demo = await db.Users.AnyAsync(x => x.Id == g.MemberId && x.Demo);
        var sample = demo && cycle == 1 && skills[0].Name == "C#" && g.Created < DateTime.UtcNow.AddDays(-10);
        string[] types = ["Lesson", "Practice", "Practical", "Revision"];
        string[] actions = ["Foundations", "Applied concepts", "Real-world scenarios", "Design decisions", "Common pitfalls", "Advanced patterns"];
        string[] specials = ["Dependency injection in Angular", "SQL query optimization", "Design a URL shortener", "C# async and await"];
        var old = plan.Count > 0;
        var bio = await db.Profiles.SingleAsync(x => x.MemberId == g.MemberId);
        var suggestions = !old && bio.Consent && !demo ? await ai.Design(g, bio, ranked) : null;
        for (int d = 1; d <= 30; d++)
            for (int i = 0; i < rules.Tasks; i++)
            {
                var a = old ? plan.Where(a => a.Day == d).ElementAtOrDefault(i) : null;
                if (a?.Done != null || old && (a == null || d <= Math.Min(30, (DateTime.UtcNow - plan[0].Created).Days + 1)))
                    continue;
                var k = (d * 3 + i * 2 - 3) % ranked.Count;
                var focus = (i < 2 && d % 3 != 0) ? ranked[(d + i - 1) % Math.Min(3, ranked.Count)] : ranked[k];
                if (sample && d == 1 && skills.Count >= 6)
                    focus = skills[new[] { 2, 3, 4, 0 }[i]];
                var idea = suggestions?.FirstOrDefault(x => x.Day == d);
                if (idea != null && i == 0)
                    focus = ranked.First(x => x.Id == idea.SkillId);
                var title = idea != null && i == 0 ? idea.Title : sample && d == 1 ? specials[i] : focus.Name + " · " + actions[(d + i - 1) % actions.Length];
                if (a == null)
                {
                    a = new Activity { GoalId = g.Id, Day = d, Cycle = cycle, Kind = types[i], Minutes = Math.Max(1, g.Minutes / rules.Tasks + (i < g.Minutes % rules.Tasks ? 1 : 0)) };
                    if (demo && d == 1 && i == 0 && cycle == 1)
                        a.Done = DateTime.UtcNow;
                    db.Add(a);
                    plan.Add(a);
                }
                a.Title = title;
                a.SkillId = focus.Id;
                a.Outcome = idea != null && i == 0 ? idea.Outcome : "Apply " + focus.Name + " to a work scenario and explain your decision.";
            }
        await db.SaveChangesAsync();
        return plan;
    }
    static string[] Shuffle(IEnumerable<string> a) => a.OrderBy(_ => Random.Shared.Next()).ToArray();
    static Item Make(Entry skill, Item? basis, string format, string difficulty, int serial, string topic)
    {
        var context = new[] { "during a peer review", "before a deadline", "during onboarding", "when investigating a failure", "in a pilot project", "under a limited budget", "after a customer complaint", "when documenting a decision", "during planning", "after a change" }[serial % 10];
        var subject = topic == "" ? skill.Name : skill.Name + " / " + topic;
        string good = basis?.Answer ?? "Define a measurable outcome and validate it";
        string[] options = basis?.Options.As<string[]>() ?? [good, "Skip validation", "Assume the first result is representative"];
        var why = basis?.Explanation ?? "Define a baseline, test one change, and measure the result against your goal.";
        var stem = basis?.Prompt ?? "How should you evaluate a change to " + subject + "?";
        var prompt = $"For {subject}, {context}, {char.ToLower(stem[0])}{stem[1..]}";
        var answer = good;
        if (format == "True or false")
        {
            var index = Random.Shared.Next(options.Length);
            prompt += " Proposed answer: " + options[index] + ". Is this appropriate?";
            answer = options[index] == good ? "True" : "False";
            options = ["True", "False"];
        }
        else if (format == "Multiple select")
        {
            string extra = "Validate the outcome against a defined success criterion";
            prompt += " Select the solution and one sound verification step.";
            answer = good + "|" + extra;
            options = [.. options, extra];
        }
        else if (format != "Single choice")
        {
            prompt += " " + (format switch
            {
                "Practical" => "Produce a worked example and a test for the result.",
                "Logical reasoning" => "Explain which assumption could invalidate your conclusion.",
                "Problem solving" => "Compare two solutions and identify a failure mode.",
                _ => "Explain your decision with one concrete example."
            });
            options = [];
            answer = Keywords(good + " " + why);
            why = good + ". " + why;
        }
        return new Item { Prompt = prompt, Answer = answer, Options = Shuffle(options).Json(), SkillId = skill.Id, Explanation = why, Format = format, Difficulty = difficulty, Source = basis?.Source.StartsWith("https://") == true ? basis.Source : "Editorial practice variant" };
    }
    public async Task<int> Begin(string id, Start input)
    {
        var g = await db.Goals.SingleAsync(x => x.MemberId == id && x.Active);
        var p = await db.Profiles.SingleAsync(x => x.MemberId == id);
        var rules = await db.Config(g.RoleId);
        Check(input.Count is >= 1 and <= 30 && input.Topic.Length <= 90 && input.Mode.Length is > 0 and < 70 && (input.Format == "Mixed" || Formats.Contains(input.Format)), "Invalid session settings.");
        var period = Period(input.Mode);
        if (input.Mode == "Daily challenge")
        {
            var member = await db.Users.AsNoTracking().SingleAsync(x => x.Id == id);
            var date = Platform.Date(DateTime.UtcNow, member.Zone);
            period = "D" + date.ToString("yyyyMMdd");
            var completed = await db.Sessions.Where(x => x.MemberId == id && x.Mode == "Daily challenge" && x.Submitted > DateTime.UtcNow.AddDays(-3)).Select(x => new { x.Id, x.Submitted }).ToListAsync();
            var match = completed.FirstOrDefault(x => Platform.Date(x.Submitted!.Value, member.Zone) == date);
            if (match != null)
                return match.Id;
        }
        if (period != "" && await db.Sessions.FirstOrDefaultAsync(a => a.MemberId == id && a.Period == period) is Attempt previous)
            return previous.Id;
        if (input.ActivityId != null)
            Check(await db.Roadmap.AnyAsync(x => x.Id == input.ActivityId && x.GoalId == g.Id), "Unknown activity.");
        var weekly = period.StartsWith('W');
        var daily = period.StartsWith('D');
        var initial = input.Mode == "Initial assessment";
        var count = weekly ? rules.Knowledge + rules.Scenarios + rules.Practical : daily ? rules.Daily : initial ? 10 : input.Count;
        var skills = await Skills(g);
        var pool = skills.OrderByDescending(x => x.Priority).Select(x => x.Id).ToList();
        if (input.Mode.StartsWith("Weak"))
            pool = pool.Take(3).ToList();
        if (input.Mode == "Latest trends")
        {
            var updates = await db.Catalog.Where(x => x.Kind == "News" && x.Enabled && pool.Contains(x.ParentId ?? 0)).OrderByDescending(x => x.Created).Select(x => x.ParentId!.Value).ToListAsync();
            if (updates.Count > 0)
                pool = updates.Distinct().ToList();
        }
        if (input.Mode.StartsWith("Random"))
            pool = pool.OrderBy(_ => Random.Shared.Next()).ToList();
        if (input.SkillId != 0 && !weekly && !initial && !daily)
            pool = [input.SkillId];
        var catalog = await db.Catalog.Where(e => e.Enabled && e.Kind == "Skill" && pool.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        Check(pool.Count > 0 && catalog.Count == pool.Count, "Select an available skill first.");
        var bank = await db.Questions.Where(x => x.Enabled && pool.Contains(x.SkillId) && (x.OwnerId == null || x.OwnerId == id)).ToListAsync();
        var seen = await db.Answers.Where(a => a.Attempt!.MemberId == id && a.Attempt.Submitted != null).OrderByDescending(x => x.Id).Select(a => new { a.ItemId, a.Score }).Take(150).ToListAsync();
        var selected = new List<Item>();
        var retry = input.Mode.StartsWith("Previously");
        if (retry)
        {
            var missed = seen.DistinctBy(x => x.ItemId).Where(x => x.Score < 70).Select(x => x.ItemId);
            selected = bank.Where(x => missed.Contains(x.Id)).Take(count).ToList();
            Check(selected.Count > 0, "No incorrect questions in this selection yet.");
            count = selected.Count;
        }
        var forced = weekly || daily || initial ? "Mixed" : input.Format != "Mixed" ? input.Format : input.Mode switch
        {
            "Interview preparation" => "Written",
            "Scenario practice" => "Scenario",
            "Practical challenges" => "Practical",
            _ => input.Format
        };
        var difficulty = input.Mode.StartsWith("Advanced") ? "Advanced" : input.Difficulty;
        if (difficulty == "Adaptive")
            difficulty = (skills.Find(x => x.Id == pool[0])?.Score ?? p.Years * 10) switch
            {
                < 40 => "Beginner",
                >= 80 => "Advanced",
                _ => "Intermediate"
            };
        Check(new[] { "Beginner", "Intermediate", "Advanced" }.Contains(difficulty), "Invalid difficulty.");
        if (ai.Available && p.Consent && !retry && forced != "Coding")
        {
            var role = (await db.Catalog.FindAsync(g.RoleId))!.Name;
            var profession = (await db.Catalog.FindAsync(p.ProfessionId))!.Name;
            var level = (await db.Catalog.FindAsync(g.LevelId))!.Name;
            var focus = catalog[pool[0]];
            var formats = forced == "Mixed" ? Formats[..^1] : new[] { forced };
            var news = await db.Catalog.Where(e => e.Kind == "News" && e.ParentId == focus.Id).OrderByDescending(x => x.Created).Take(3).Select(x => x.Details).ToListAsync();
            var generated = await ai.Generate(new
            {
                role,
                profession,
                level,
                p.Years,
                skills,
                input.Topic,
                input.Mode,
                news
            }, formats, catalog.Values.ToList(), count, difficulty);
            foreach (var q in generated)
            {
                if (bank.Any(x => Similar(x.Prompt, q.Prompt)))
                    continue;
                q.OwnerId = id;
                bank.Add(q);
                db.Add(q);
            }
        }
        string[] mix = ["Single choice", "Single choice", "True or false", "Multiple select", "Scenario", "Single choice", "Logical reasoning", "Problem solving", "Practical", "Written"];
        for (int i = selected.Count; i < count; i++)
        {
            var key = pool[(i + (daily ? DateTime.UtcNow.DayOfYear % 3 : 0)) % pool.Count];
            var format = weekly ? i < rules.Knowledge ? mix[i % 4] : i < rules.Knowledge + rules.Scenarios ? "Scenario" : "Practical" : daily && i == count - 1 ? "Scenario" : forced == "Mixed" ? mix[i % mix.Length] : forced;
            var candidates = bank.Where(q => q.Format == format && (q.SkillId == key || format is "Practical" or "Coding") && !selected.Any(x => x.Prompt == q.Prompt)).OrderByDescending(q => input.Topic != "" && q.Source == "Concept · " + input.Topic).ThenBy(q => seen.Any(s => s.ItemId == q.Id)).ThenBy(q => q.Id != 0).ThenBy(q => q.Difficulty != difficulty).ThenBy(_ => Random.Shared.Next());
            var item = candidates.FirstOrDefault();
            if (!weekly && format != "Coding")
            {
                var generated = bank.FirstOrDefault(q => q.Id == 0 && q.Source.StartsWith("AI draft") && !selected.Contains(q) && (forced == "Mixed" || q.Format == format));
                if (generated != null)
                {
                    item = generated;
                    format = generated.Format;
                }
            }
            if (format == "Coding")
                Check(item != null, "Choose C# and one coding challenge, or ask an administrator to add more coding tasks.");
            if (item == null || format != "Coding" && format != "Practical" && item.Source != "Concept · " + input.Topic && seen.Take(25).Any(s => s.ItemId == item.Id))
            {
                var basis = bank.Where(q => q.SkillId == key && q.Format == "Single choice" && q.OwnerId == null).OrderByDescending(q => q.Source == "Concept · " + input.Topic).ThenBy(_ => Random.Shared.Next()).FirstOrDefault();
                Check(basis != null || await db.Users.AnyAsync(x => x.Id == id && x.Demo), "No reviewed material for this topic. Enable the AI provider or choose another topic.");
                var serial = i + seen.Count;
                do
                {
                    item = Make(catalog[key], basis, format, difficulty, serial++, input.Topic);
                }
                while (selected.Any(x => x.Prompt == item.Prompt) && serial < i + seen.Count + 11);
                item = bank.FirstOrDefault(x => x.Prompt == item.Prompt && x.Format == format && !selected.Contains(x)) ?? item;
                if (item.Id == 0)
                {
                    item.OwnerId = id;
                    db.Add(item);
                }
            }
            selected.Add(item!);
        }
        var attempt = new Attempt { MemberId = id, GoalId = g.Id, Mode = input.Mode, Period = period == "" ? null : period, Limit = input.Timed && !daily ? count * 90 : 0, ActivityId = input.ActivityId };
        db.Add(attempt);
        foreach (var question in selected)
            db.Add(new Response { Attempt = attempt, Question = question });
        await db.SaveChangesAsync();
        return attempt.Id;
    }
    public static bool Similar(string a, string b)
    {
        var left = Regex.Split(a.ToLowerInvariant(), @"\W+").ToHashSet();
        var right = Regex.Split(b.ToLowerInvariant(), @"\W+").ToHashSet();
        return left.Intersect(right).Count() > .82 * left.Union(right).Count();
    }
    public async Task<object> Load(string id, int key)
    {
        var session = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == key && x.MemberId == id) ?? throw new InvalidInput("Session not found.");
        var finished = session.Submitted != null;
        var questions = await db.Answers.AsNoTracking().Include(x => x.Question).Where(x => x.AttemptId == key).OrderBy(x => x.Id).ToListAsync();
        return new
        {
            session,
            serverTime = DateTime.UtcNow,
            questions = questions.Select(x =>
            {
                var q = x.Question;
                return new
                {
                    x.Id,
                    x.Value,
                    x.Flag,
                    q.SkillId,
                    q.Format,
                    q.Prompt,
                    q.Difficulty,
                    x.ItemId,
                    options = q.Options.As<string[]>().OrderBy(o => StableOrder(o, x.Id)),
                    answer = finished ? q.Answer : null,
                    feedback = finished ? x.Feedback : null,
                    score = finished ? x.Score : (int?)null,
                    explanation = finished ? q.Explanation : null,
                    source = finished ? q.Source : null,
                    ai = q.Source.StartsWith("AI draft")
                };
            }),
            scores = await db.Scores.Where(x => x.AttemptId == key).ToListAsync()
        };
    }
    static uint StableOrder(string text, int seed) => BitConverter.ToUInt32(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(seed + text)));
    public async Task SaveAnswer(string id, Save data)
    {
        var answer = await db.Answers.Include(x => x.Attempt).SingleOrDefaultAsync(x => x.Id == data.Id && x.Attempt!.MemberId == id) ?? throw new InvalidInput("Question unavailable.");
        var a = answer.Attempt!;
        Check(data.Value.Length <= 12000 && a.Submitted == null && (a.Limit == 0 || a.Created.AddSeconds(a.Limit + 2) > DateTime.UtcNow), "This session has ended or the response is too long.");
        answer.Value = data.Value;
        answer.Flag = data.Flag;
        db.Entry(a).Property(x => x.Seconds).IsModified = true;
        await db.SaveChangesAsync();
    }
    public async Task Finish(string id, int key)
    {
        var a = await db.Sessions.SingleOrDefaultAsync(x => x.Id == key && x.MemberId == id) ?? throw new InvalidInput("Session unavailable.");
        if (a.Submitted != null)
            return;
        var g = await db.Goals.SingleAsync(x => x.Id == a.GoalId);
        var p = await db.Profiles.SingleAsync(x => x.MemberId == id);
        var answers = await db.Answers.Include(x => x.Question).Where(x => x.AttemptId == key).ToListAsync();
        var rules = await db.Config(g.RoleId);
        var prior = await Skills(g);
        if (a.Mode == "Daily challenge")
            Check(answers.Count > 0 && answers.All(x => !string.IsNullOrWhiteSpace(x.Value)), "Answer every question to complete your challenge day.");
        var zone = await db.Users.Where(x => x.Id == id).Select(x => x.Zone).SingleAsync();
        var evaluated = new List<(Response r, int score, string feedback)>();
        foreach (var r in answers)
        {
            var q = r.Question;
            var v = r.Value.Trim();
            int score = 0;
            string feedback = "Skipped";
            if (v != "")
            {
                if (Choice(q.Format))
                {
                    score = Scoring.GradeChoice(v, q.Answer);
                    feedback = score == 100 ? "Correct." : "The selection does not match the complete solution.";
                }
                else if (q.Format == "Coding")
                {
                    var result = p.Consent ? await ai.RunCode(q, v) : null;
                    Check(result != null, "Code requires consent and a configured isolated Judge0 service. Clear this answer to skip it.");
                    score = result!.Scores[0];
                    feedback = result.Feedback;
                }
                else
                {
                    var decision = p.Consent ? await ai.Grade(q, v, rules.Rubric) : null;
                    score = decision == null ? Scoring.Rubric(v, q.Source.StartsWith("AI") ? Keywords(q.Answer) : q.Answer) : Scoring.Weighted(decision.Scores, rules.Rubric);
                    feedback = decision?.Feedback ?? "Local keyword estimate. Compare the main ideas with the model answer below.";
                }
            }
            evaluated.Add((r, score, feedback));
        }
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var today = DateTime.UtcNow.Date;
        var priorIds = await db.Answers.Where(x => x.Attempt!.MemberId == id && x.Attempt.Submitted >= today.AddDays(-6)).Select(x => x.ItemId).ToListAsync();
        var history = await db.Sessions.Where(x => x.MemberId == id && x.Submitted != null).OrderByDescending(x => x.Submitted).ToListAsync();
        int xp = 0;
        var available = Math.Max(0, rules.XpCap - history.Where(x => x.Submitted >= today).Sum(x => x.Xp));
        void Credit(string type, string reference, int amount)
        {
            var applied = Math.Min(amount, available - xp);
            if (applied <= 0)
                return;
            xp += applied;
            db.Add(new Points { MemberId = id, Amount = applied, Source = $"assessment-{key}-{reference}", Type = type, Created = DateTime.UtcNow });
        }
        foreach (var (r, score, feedback) in evaluated)
        {
            r.Feedback = feedback;
            r.Score = score;
            if (!priorIds.Contains(r.ItemId) && score >= 70)
                Credit(r.Question.Format is "Practical" or "Coding" ? "Practical task" : "Correct answer", "answer-" + r.Id, r.Question.Difficulty switch
                {
                    "Beginner" => 5,
                    "Advanced" => 15,
                    _ => 10
                });
        }
        foreach (var group in answers.GroupBy(x => x.Question.SkillId))
        {
            int? old = prior.Find(x => x.Id == group.Key)?.Score;
            var result = Scoring.Avg(group.Select(x => x.Score));
            int current = old == null ? result : (old.Value * .65 + result * .35).Round();
            db.Add(new Evidence { AttemptId = key, SkillId = group.Key, Score = current, Previous = old ?? 0 });
            if (old is not null && current > old && xp > 0 && a.Period == null)
                Credit("Skill improvement", "improve-" + group.Key, 3);
            if (current >= 90 && old is < 90 && xp > 0)
                Credit("Skill mastery", "mastery-" + group.Key, 5);
        }
        var recent = await db.Answers.Where(x => x.Attempt!.GoalId == g.Id && x.Attempt.Submitted != null).Include(x => x.Question).OrderByDescending(x => x.Attempt!.Submitted).ThenByDescending(x => x.Id).Take(60).ToListAsync();
        var all = answers.Concat(recent).ToArray();
        var previous = history.FirstOrDefault(x => x.GoalId == g.Id)?.Breakdown.As<int[]>() ?? [];
        // A focused session must not wipe out evidence for an untested dimension.
        int Part(int index, Func<Item, bool> test) => Scoring.Avg(all.Where(x => test(x.Question)).Select(x => x.Score), previous.ElementAtOrDefault(index));
        a.Submitted = DateTime.UtcNow;
        a.Seconds = Math.Min(a.Limit == 0 ? 86400 : a.Limit, (int)(a.Submitted.Value - a.Created).TotalSeconds);
        a.Accuracy = Scoring.Avg(answers.Select(x => x.Score));
        a.Practical = Part(1, q => q.Format is "Practical" or "Coding");
        if (xp > 0)
        {
            if (a.Period?.StartsWith('W') == true)
                Credit("Weekly assessment", "weekly", 50);
            if (a.Period?.StartsWith('D') == true)
                Credit("Daily challenge", "daily", 20);
            if (!history.Any(x => x.Submitted >= today && x.Xp > 0))
            {
                var days = Scoring.Streak(history.Where(x => x.Xp > 0).Append(a).Select(x => x.Submitted!.Value), zone);
                if (days > 1)
                    Credit("Consistent learning", "streak", 2);
            }
            if ((history.Count(x => x.Xp > 0) + 1) % 10 == 0)
                Credit("Learning milestone", "milestone", 5);
        }
        a.Xp = xp;
        if (a.ActivityId != null)
            await db.Roadmap.Where(x => x.Id == a.ActivityId && x.GoalId == g.Id).ExecuteUpdateAsync(b => b.SetProperty(x => x.Done, a.Submitted));
        await db.SaveChangesAsync();
        var skills = await Skills(g);
        int[] breakdown = [Part(0, q => Choice(q.Format)), a.Practical, Part(2, q => q.Format is "Problem solving" or "Logical reasoning"), Scoring.Avg(skills.Select(x => x.Score ?? 0)), Part(4, q => q.Format == "Scenario"), Part(5, q => q.Format == "Written")];
        a.Breakdown = breakdown.Json();
        a.Readiness = Scoring.Weighted(breakdown, rules.Weights);
        a.Interview = Scoring.Weighted(breakdown, [15, 10, 20, 5, 20, 30]);
        a.Consistency = (100d * history.Append(a).Where(x => x.Submitted >= today.AddDays(-6)).Select(x => x.Submitted!.Value.Date).Distinct().Count() / 7).Round();
        int streak = Scoring.Streak(history.Append(a).Select(x => x.Submitted!.Value), zone);
        var count = await db.Answers.CountAsync(x => x.Attempt!.MemberId == id && x.Attempt.Submitted != null);
        bool[] checks = [true, streak >= 7, a.Accuracy == 100, a.Practical >= 80, streak >= 3, skills.Any(s => s.Score >= 90), history.Count > 0 && history[0].Submitted < today.AddDays(-1), count >= 100, a.Readiness >= 85];
        var badges = await db.Catalog.Where(x => x.Kind == "Badge").OrderBy(x => x.Id).ToListAsync();
        for (int i = 0; i < badges.Count; i++)
        {
            var badge = badges[i];
            if (!badge.Enabled || !(i < checks.Length ? checks[i] : int.TryParse(badge.Details, out var threshold) && count >= threshold) || await db.Awards.AnyAsync(x => x.MemberId == id && x.BadgeId == badge.Id))
                continue;
            db.Add(new Award { MemberId = id, BadgeId = badge.Id });
            db.Add(new Notice { MemberId = id, Title = "Badge earned · " + badge.Name, Route = "achievements" });
        }
        var previousResult = history.FirstOrDefault(x => x.GoalId == g.Id);
        if (previousResult != null && a.Readiness > previousResult.Readiness)
            db.Add(new Notice { MemberId = id, Title = $"Readiness improved by {a.Readiness - previousResult.Readiness} points", Route = "analytics" });
        if (a.Xp > 0 && p.Public)
            db.Add(new Notice { MemberId = id, Title = $"Leaderboard updated · +{a.Xp} XP", Route = "leaderboard" });
        await Plan(g, skills, adapt: true);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
