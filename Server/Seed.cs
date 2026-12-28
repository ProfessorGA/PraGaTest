using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Forge;

public record Track(string Name, string Industry, string Profession, string Target, string Skills, string Task, string Key);
public static class Seed
{
    public static readonly Track[] People = [
        new("Alen","Information Technology","Software Engineer","Senior Full Stack .NET Developer","C#|ASP.NET Core|Angular|SQL Server|System Design|Cloud|REST APIs|Design Patterns|Docker|Communication","Design a safe retry path for an order endpoint. A timeout sometimes occurs after payment succeeds. Describe storage, error handling and a test.","idempotency|key|unique|transaction|duplicate|test"),
        new("Maya","Information Technology","QA Engineer","QA Lead","Test Design|API Testing|Automation|SQL Server|Performance Testing|Communication","Create a test plan for password reset links that expire after 30 minutes. Cover boundary conditions and token reuse.","expired|reuse|invalid|boundary|expected|valid"),
        new("James","Finance","Accountant","Senior Accountant","Reconciliation|Financial Reporting|Internal Controls|Forecasting|Excel|Communication","A ledger shows 4,200. The bank shows 4,500. A 350 cheque is pending and a 50 interest credit is missing from the ledger. Reconcile and show both adjusted balances.","4150|interest|cheque|credit|ledger|bank"),
        new("Aisha","Marketing","Digital Marketing Executive","Digital Marketing Manager","SEO|Attribution|Campaign Analytics|A/B Testing|Forecasting|Communication","Compare two campaigns. A costs 600 for 30 conversions. B costs 900 for 60. Calculate acquisition costs and plan a measured budget change.","20|15|conversion|budget|test|quality"),
        new("Noah","Customer Service","Customer Support Engineer","Customer Support Lead","Ticket Triage|Escalation|Root Cause Analysis|Service Metrics|API Testing|Communication","A customer reports lost access before payroll. Draft a reply, triage the impact and define an escalation and update plan.","impact|access|priority|escalate|update|time")
    ];
    public static readonly string[] Categories = ["Mandatory", "Mandatory", "Mandatory", "Industry-specific", "Advanced", "Emerging", "Practical experience", "Recommended", "Emerging", "Soft skills"];
    public const string Content = """
C#~A service waits for several independent network reads. How can it release the calling thread while waiting?~Await the asynchronous operations~Block on each Result~Add a lock around the reads~Await suspends the method until completion. Blocking ties up a thread, while a lock serializes access without making the operation asynchronous.~https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/
ASP.NET Core~What is the appropriate default lifetime for a request-specific database context?~Scoped~Singleton~Static global field~A scope normally lasts one request. A singleton or a static context would share mutable tracking state across concurrent requests.~https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection
Angular~Several components need a shared data service. What gives them one instance across the application by default?~Provide the service in the root injector~Declare it in every component provider list~Construct it in each component~A root provider shares the instance. Component providers create local instances and manual construction bypasses dependency injection.~https://angular.dev/guide/di
SQL Server~A query filters by customer and sorts by date. What should you inspect before adding an index?~The actual execution plan and logical reads~The database file name~The number of application screens~The execution plan exposes scans, sorts and estimates. File names and screen counts do not measure query work.~https://learn.microsoft.com/sql/relational-databases/performance/execution-plans
System Design~A message consumer receives the same payment event twice. How should it prevent a second charge?~Atomically record a unique event ID with the effect~Increase the request timeout~Add more consumers~Idempotency makes retries safe. A timeout adjustment or additional consumers cannot prevent a duplicate effect.~https://learn.microsoft.com/azure/architecture/patterns/
Cloud~How can a service recover from intermittent network failures without flooding a dependency?~Bounded retries with backoff and jitter~Retry continuously with no delay~Disable all timeouts~Backoff spaces requests and jitter prevents synchronized bursts. Unbounded retries and missing deadlines can exhaust resources.~https://learn.microsoft.com/azure/architecture/patterns/retry
REST APIs~Which response is appropriate after creating a resource synchronously?~201 Created with its location~404 Not Found~503 Service Unavailable~201 indicates creation. A 404 describes a missing resource and a 503 indicates temporary unavailability.~https://developer.mozilla.org/en-US/docs/Web/HTTP/Status
Design Patterns~A checkout needs interchangeable discount algorithms. Which pattern directly models this requirement?~Strategy~Singleton~Observer~Strategy encapsulates interchangeable behavior. Singleton controls instance count and Observer broadcasts changes.~https://refactoring.guru/design-patterns/strategy
Docker~What keeps build tools out of a final runtime image?~Copy artifacts into a separate runtime stage~Install extra compilers at startup~Include the whole build directory~A multi-stage build separates compilation from execution. Bundling tools or the full workspace increases image size.~https://docs.docker.com/build/building/multi-stage/
Communication~A stakeholder needs to decide between two plans today. How should you open the briefing?~State the decision, options and main trade-off~Read the entire project log~List unexplained acronyms~A decision summary gives context and consequences. A raw log or unexplained terms obscure the choice.~https://www.plainlanguage.gov/
Test Design~A form accepts integers 1 through 10. Which tests target both boundaries?~0, 1, 10 and 11~4, 5 and 6~Only 1~Boundary tests include values just inside and outside the accepted range. Middle values and a single endpoint miss these transitions.
API Testing~What checks a successful create request most thoroughly?~Verify status, response schema and persisted state~Check only latency~Check the button color~Contract and state checks reveal incorrect side effects that timing and appearance cannot detect.
Automation~A browser test fails intermittently while fetching data. What is the most reliable synchronization?~Wait for the expected visible state~Sleep for one second~Ignore intermittent failures~A condition-based wait responds to actual readiness. A fixed delay is fragile and ignored failures hide defects.
Performance Testing~Which measurement exposes slow requests hidden by an average?~95th percentile latency~Total source lines~Median alone~A high percentile describes tail behavior. Source length is unrelated and the median hides the slowest requests.
Reconciliation~How should a cheque recorded in the ledger but still outstanding be treated?~Deduct it from the bank statement balance in the reconciliation~Record a second payment~Ignore the difference~The payment is already in the ledger. Adjust the bank side for timing and avoid duplicating the entry.
Financial Reporting~A customer pays in advance for work next quarter. Which account initially represents the obligation?~Deferred revenue~Sales expense~Accumulated depreciation~The service is still owed. A liability records that obligation until performance, whereas expenses and depreciation describe costs.
Internal Controls~How can an organization reduce the risk of unauthorized payments?~Separate vendor setup and payment approval~Share approval credentials~Remove review steps~Independent approval makes a single person less able to create and pay a fictitious vendor. Shared access obscures accountability.
Forecasting~How should you communicate demand uncertainty?~Model base, downside and upside cases~Use one unexplained point estimate~Delete all unusual months~Scenarios expose sensitive assumptions. An unexplained estimate hides variability and deleting observations can bias results.
Excel~Which tool summarizes sales by region and month without rewriting the raw table?~PivotTable~Spell check~Freeze panes~Pivot tables group data and aggregate measures. Spelling and display preferences do not calculate totals.
SEO~Two pages contain equivalent content and both must remain accessible. How can you signal the preferred URL?~Set a consistent canonical link~Change the background color~Add unrelated keywords~A canonical link indicates a preferred version. Styling and keyword stuffing do not resolve duplication.
Attribution~What does a last-click attribution model credit?~The final eligible click before conversion~Every channel equally~Only the first impression~Last-click assigns credit to the last eligible interaction. It can understate earlier discovery, unlike a linear or first-touch model.
Campaign Analytics~A campaign spends 500 and produces 25 purchases. What is its cost per purchase?~20~25~500~Divide spend by purchases. The purchase count and total budget are not unit costs.
A/B Testing~How can a landing-page test reduce selection bias?~Randomly allocate eligible visitors~Send returning visitors only to B~Run B only on holidays~Random allocation balances groups in expectation. Audience and seasonal differences can confound results.
Ticket Triage~Two tickets arrive together. What should determine which is handled first?~Business impact and urgency~Length of the email~Alphabetical order~Impact and urgency identify time-sensitive disruption. Formatting and alphabetical order do not capture business risk.
Escalation~A service outage exceeds your team's authority. What should accompany an escalation?~Impact, reproduction steps, evidence and owner~Only a ticket number~An unsupported root cause~A concise handoff enables action. A bare ID omits context and speculation can misdirect recovery.
Root Cause Analysis~What best tests a suspected incident cause?~Reproduce the symptom under controlled conditions~Blame the last person on call~Assume correlation proves causation~A controlled reproduction distinguishes a mechanism from coincidence. Timing and blame provide no such test.
Service Metrics~Which metric tracks how long customers wait for an initial reply?~First response time~Total monthly ticket volume~Net revenue~First response measures the delay to first reply. Volume and revenue do not capture elapsed waiting time.
""";
    public static async Task Init(IServiceProvider sp, Db db, IConfiguration cfg)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<Member>>();
        if (!await roles.RoleExistsAsync("Admin"))
            await roles.CreateAsync(new IdentityRole("Admin"));
        if (cfg["Admin:Email"] is string {Length:>3} mail && cfg["Admin:Password"] is string pwd && await users.FindByEmailAsync(mail) == null)
        {
            var admin = new Member { Email = mail, UserName = mail, EmailConfirmed = true };
            var r = await users.CreateAsync(admin, pwd);
            if (!r.Succeeded)
                throw new InvalidOperationException("Check bootstrap administrator credentials.");
            await users.AddToRoleAsync(admin, "Admin");
        }
        if (await db.Catalog.AnyAsync())
            return;
        
        async Task<Entry> Add(string kind, string name, int? parent = null, string details = "")
        {
            var row = db.Catalog.Local.FirstOrDefault(x => x.Kind == kind && x.Name == name);
            if (row != null)
                return row;
            var entry = new Entry { Kind = kind, Name = name, ParentId = parent, Details = details };
            db.Add(entry);
            await db.SaveChangesAsync();
            return entry;
        }
        await Add("Settings", "Global", null, new Rules().Json());
        foreach (var s in new[] { "Entry", "Intermediate", "Senior", "Lead", "Principal" })
            await Add("Level", s);
        foreach (var s in new[] { "First Assessment", "Seven-Day Streak", "Perfect Score", "Problem Solver", "Consistent Learner", "Skill Master", "Comeback Learner", "100 Questions Completed", "Interview Ready" })
            await Add("Badge", s);
        foreach (var s in new[] { "ASP.NET MVC", "JavaScript", "jQuery", "Python", "React", "TypeScript", "Git", "Azure", "Entity Framework", "LINQ", "Microservices", "CI/CD", "Unit Testing", "Leadership", "Project Management", "Power BI", "Google Ads", "Scrum", "Salesforce" })
            await Add("Skill", s);
        foreach (var track in People)
        {
            var industry = await Add("Industry", track.Industry);
            var job = await Add("Profession", track.Profession, industry.Id);
            var current = await Add("Role", track.Profession, job.Id);
            var target = await Add("Role", track.Target, job.Id);
            var i = 0;
            foreach (var name in track.Skills.Split('|'))
            {
                var skill = await Add("Skill", name);
                foreach (var role in new[] { current, target })
                    db.Add(new Requirement { SkillId = skill.Id, RoleId = role.Id, Importance = 100 - i * 4, Category = name == "Communication" ? "Soft skills" : Categories[i] });
                if (i == 0)
                    db.Add(new Item { SkillId = skill.Id, Format = "Practical", Prompt = track.Task, Answer = track.Key, Explanation = "Show your working and verify the outcome. Cover " + track.Key.Replace("|", ", ") + "." });
                i++;
            }
        }
        foreach (var line in Content.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var x = line.Split('~');
            var skill = await Add("Skill", x[0]);
            skill.Details = x[5];
            var link = x.Length > 6 ? x[6] : "Editorial question bank";
            db.Add(new Item { SkillId = skill.Id, Prompt = x[1], Options = new[] { x[2], x[3], x[4] }.Json(), Answer = x[2], Explanation = x[5], Source = link });
            db.Add(new Item { SkillId = skill.Id, Format = "True or false", Prompt = x[1] + " Proposed answer: " + x[3] + ". Is this appropriate?", Options = new[] { "True", "False" }.Json(), Answer = "False", Explanation = x[5], Source = link, Difficulty = "Beginner" });
            db.Add(new Item { SkillId = skill.Id, Format = "Scenario", Prompt = x[1] + " A colleague suggests “" + x[4] + "”. Explain what you would do instead and why.", Answer = Study.Keywords(x[2] + " " + x[5]), Explanation = x[2] + ". " + x[5], Source = link, Difficulty = "Advanced" });
            await Add("Article", x[0] + " • " + x[2], skill.Id, x[5] + "|" + link);
        }
        var code = await Add("Skill", "C#");
        db.Add(new Item { SkillId = code.Id, Format = "Coding", Prompt = "In C#, read one line of space-separated integers and print the sum of distinct even values. Sample input: 2 2 3 4. Expected output: 6.", Answer = "Filter by parity, apply Distinct and sum using a long accumulator.", Explanation = "Use a HashSet to track values already added. Handle zero, negative numbers and duplicates.", Tests = """[["2 2 3 4","6"],["1 3","0"],["-2 4 4 0","2"]]""", Difficulty = "Advanced" });
        await db.SaveChangesAsync();
        
    }
    public static async Task<Member> Sample(Db db, UserManager<Member> users, int index)
    {
        var track = People[index];
        var rows = await db.Catalog.ToListAsync();
        int Id(string kind, string name) => rows.Single(x => x.Kind == kind && x.Name == name).Id;
        var m = new Member { Demo = true, Email = Guid.NewGuid().ToString("N") + "@demo.invalid", UserName = "preview-" + Guid.NewGuid().ToString("N"), EmailConfirmed = true };
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!(await users.CreateAsync(m)).Succeeded)
            throw new InvalidInput("Cannot start preview.");
        var id = m.Id;
        var today = DateTime.UtcNow.Date;
        db.Add(new Bio { MemberId = id, Name = track.Name, Alias = track.Name, IndustryId = Id("Industry", track.Industry), ProfessionId = Id("Profession", track.Profession), CurrentRoleId = Id("Role", track.Profession), Years = 5, Relevant = 5, Country = "India", Location = "Bengaluru", Education = "Bachelor’s degree", Responsibilities = "Project delivery and team collaboration" });
        var g = new Goal { MemberId = id, RoleId = Id("Role", track.Target), LevelId = Id("Level", "Senior"), Location = "Remote", Created = today.AddDays(-12) };
        db.Add(g);
        foreach (var name in (index == 0 ? "C#|ASP.NET MVC|ASP.NET Core|Angular|SQL Server|JavaScript|jQuery|REST APIs" : track.Skills).Split('|'))
            db.Add(new ClaimSkill { MemberId = id, SkillId = Id("Skill", name), Level = 3 });
        await db.SaveChangesAsync();
        var req = await db.Requirements.Where(x => x.RoleId == g.RoleId && x.ResearchId == null).OrderByDescending(x => x.Importance).ToListAsync();
        var questions = await db.Questions.Where(x => x.Format == "Single choice" && x.OwnerId == null).ToListAsync();
        int[] scores = [88, 82, 68, 78, 55, 62, 85, 70, 60, 72];
        for (int d = 12; d >= 1; d--)
        {
            var time = today.AddDays(-d).AddHours(10);
            var s = new Attempt { MemberId = id, GoalId = g.Id, Mode = d == 12 ? "Initial assessment" : d == 7 ? "Weekly assessment" : d % 3 == 0 ? "Topic practice" : "Daily challenge", Created = time, Submitted = time.AddMinutes(8), Seconds = 480, Accuracy = 80, Readiness = 72 - (d - 1) * 6 / 7, Practical = 68, Interview = 71, Consistency = Math.Min(100, (13 - d) * 15), Xp = 200 + (d == 7 ? 50 : 0), Breakdown = new[] { 80, 68, 70, 70, 66, 74 }.Json() };
            db.Add(s); db.Add(new Points{MemberId=id,Type=s.Mode,Amount=s.Xp,Created=time,Source="sample-"+d});
            await db.SaveChangesAsync();
            var j = 0;
            foreach (var r in req)
            {
                var v = scores[j%scores.Length] - (d - 1);
                db.Add(new Evidence { AttemptId = s.Id, SkillId = r.SkillId, Score = v, Previous = v - 1, Created = time });
                if (d == 12 || d == 7 || j < 3)
                {
                    var q = questions.First(x => x.SkillId == r.SkillId);
                    var good = (j + d) % 5 != 0;
                    db.Add(new Response { AttemptId = s.Id, ItemId = q.Id, Value = good ? q.Answer : q.Options.As<string[]>()[1], Score = good ? 100 : 0, Feedback = q.Explanation, Created = time });
                }
                j++;
            }
        }
        foreach (var badge in rows.Where(e => e.Kind == "Badge").Take(3))
            db.Add(new Award { MemberId = id, BadgeId = badge.Id });
        db.Add(new Notice { MemberId = id, Title = "You earned the Seven-Day Streak badge!", Route = "achievements" });
        db.Add(new Notice { MemberId = id, Title = "Your weekly assessment is ready", Route = "weekly" });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return m;
    }
}
