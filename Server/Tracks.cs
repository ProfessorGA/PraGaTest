using Microsoft.EntityFrameworkCore;
namespace Forge;

public static class Tracks
{
    const string Who = "https://www.who.int/news-room/fact-sheets/detail/patient-safety";
    const string Hcpc = "https://www.hcpc-uk.org/standards/standards-of-conduct-performance-and-ethics/";
    const string Nmc = "https://www.nmc.org.uk/standards/code/";
    const string Games = """
Game Developer|Game loops|frame rate changes movement speed|Scale movement by elapsed time and compare runs at different frame rates|time|frame
Unity Developer|Unity lifecycle|a Unity scene allocates memory every frame|Use the profiler to isolate repeated allocation and test reuse|profiler|allocation
Unreal Engine Developer|Unreal Engine|an Unreal actor is doing expensive work on every tick|Profile the tick and move occasional work to events|tick|event
Gameplay Programmer|Gameplay physics|a fast-moving object misses a collision|Compare continuous collision detection with fixed simulation steps|collision|step
Game Designer|Game balancing|a single strategy dominates every match|Compare win rates and test one balance change at a time|win|balance
Level Designer|Level pacing|players repeatedly get lost at a junction|Trace playtest paths and test a single visual landmark|playtest|landmark
Game Tester|Game QA|an intermittent save failure appears|Capture the build, platform, reproduction steps and expected outcome|build|reproduction
Game AI Developer|NPC behavior|an NPC alternates actions too rapidly|Record state transitions and test a cooldown between actions|state|cooldown
Technical Artist|Shader profiling|a material causes a GPU spike|Measure the GPU cost with each shader feature toggled|GPU|shader
3D Artist|Mesh optimization|a prop exceeds a mobile rendering budget|Compare silhouettes at target distances across mesh detail levels|mesh|detail
Character Designer|Character readability|two character classes look identical at a distance|Test distinct silhouettes at gameplay camera scale|silhouette|scale
Animation Developer|Animation blending|a transition makes a moving foot slide|Compare root motion and foot contact across the blend|motion|contact
Game Producer|Production planning|two teams depend on an unfinished asset|Identify the dependency owner and schedule a fallback milestone|owner|milestone
Multiplayer Backend Developer|Network simulation|two players disagree about a match result|Validate events on an authoritative server and replay the recorded sequence|server|event
Game Engine Developer|Engine architecture|a subsystem exceeds the frame budget|Trace subsystem timings and isolate the slow stage before changing it|timing|stage
Graphics Programmer|Rendering pipelines|a graphics pass causes a sudden slowdown|Capture a frame and inspect GPU timings per pass|GPU|frame
AR/VR Developer|Spatial interaction|an interaction target feels hard to reach|Test reach and comfort from multiple supported positions|reach|comfort
Game Sound Designer|Spatial audio|a warning sound is drowned out in a busy scene|Test the mix on target devices and adjust competing sound levels|mix|level
""";
    const string Medical = """
Doctor|Clinical documentation|two records conflict during a simulated handoff|Pause, reconcile the discrepancy with the responsible team and document the outcome|document|team
General Physician|Continuity of care|a follow-up has no assigned owner|Document the follow-up, assign responsibility and confirm receipt|confirm|responsibility
Medical Specialist|Referral communication|a referral does not state its question|Clarify the referral question with the sender and record the agreement|clarify|record
Registered Nurse|Nursing handover|a simulated handover omits a safety concern|Use an approved handover format, escalate the concern and verify understanding|escalate|verify
Pharmacist|Medication reconciliation|a simulation shows two inconsistent medicine lists|Flag the discrepancy and obtain clarification from the authorized team|discrepancy|clarification
Physiotherapist|Rehabilitation goals|a participant disagrees with a proposed goal|Discuss preferences and agree on a measurable goal with consent|goal|consent
Medical Laboratory Technician|Laboratory records|a simulated report has conflicting identifiers|Withhold release and escalate the identification discrepancy under local policy|escalate|identification
Radiology Technician|Imaging safety|a mock imaging request has contradictory identifiers|Pause and resolve identification with the authorized team before proceeding|pause|identification
Medical Coder|Coding integrity|a diagnosis is ambiguous in a training record|Query the responsible clinician and use documented evidence for coding|query|document
Healthcare Administrator|Patient confidentiality|a report contains unnecessary personal information|Remove excess identifiers and check access permissions before release|access|identifier
Clinical Research Associate|Research ethics|a consent record is incomplete in a fictional study|Flag the issue for ethics oversight and document the resolution|ethics|document
Biomedical Engineer|Medical equipment safety|a training device has uncertain service status|Flag it as unavailable and verify the maintenance record with the responsible team|maintenance|verify
Healthcare Data Analyst|Health data quality|an outcome dashboard shows unexpected duplicates|Validate identifiers and the denominator using authorized de-identified data|identifier|denominator
Emergency Medical Technician|Emergency handoff|a receiving team misses a critical update during a drill|Repeat the safety concern and confirm receipt using a structured handoff|confirm|handoff
Hospital Management Professional|Incident learning|similar near misses recur across wards|Review contributing system factors and track a measurable corrective action|system|action
""";
    public static async Task Install(Db db)
    {
        if (await db.Catalog.AnyAsync(e => e.Kind == "Release" && e.Name == "V3 installed"))
            return;
        var catalog = await db.Catalog.ToListAsync();
        async Task<Entry> Add(string kind, string name, int? parent = null, string details = "")
        {
            var row = catalog.Find(x => x.Name == name && x.Kind == kind);
            if (row != null)
                return row;
            row = new()
            {
                Kind = kind,
                Name = name,
                ParentId = parent,
                Details = details
            };
            db.Add(row);
            catalog.Add(row);
            await db.SaveChangesAsync();
            return row;
        }
        var data = new Dictionary<string, Entry>();
        async Task<Entry> Topic(string line, string source, bool care)
        {
            var f = line.Split('|');
            var skill = await Add("Skill", f[1]);
            data[skill.Name] = skill;
            var reason = f[3] + ". Explain what evidence would show the issue is resolved.";
            string[] options = care ? [f[3], "Assume an undocumented correction was made", "Ignore the discrepancy to avoid a delay"] : [f[3], "Change several systems at once without measuring", "Rely on a single informal observation"];
            db.Add(new Item { Format = "Single choice", SkillId = skill.Id, Prompt = $"In a simulated {f[0]} review, {f[2]}. Which response is best supported?", Options = options.OrderBy(_ => Random.Shared.Next()).ToArray().Json(), Answer = f[3], Explanation = reason, Source = source });
            foreach (var format in new[] { "Scenario", "Practical", "Written" })
                db.Add(new Item { Format = format, SkillId = skill.Id, Prompt = $"{f[0]} • {format} exercise. In a simulation, {f[2]}. " + (format == "Practical" ? "Draft a short action plan with validation and documentation." : format == "Scenario" ? "Explain your responsibilities and how to communicate the risk." : "How would you handle this in an interview? Explain the main trade-off."), Answer = f[4] + "|" + f[5], Explanation = reason, Source = source });
            await Add("Article", f[1] + " · practice brief", skill.Id, reason + "|" + (source.StartsWith("https://") ? source : "https://docs.unity3d.com/Manual/"));
            return skill;
        }
        foreach (bool care in new[] { false, true })
        {
            var industry = await Add("Industry", care ? "Medical and Healthcare" : "Gaming");
            var common = care ? new[] { "Care team|Patient safety|a near miss is observed|Report the near miss through an approved safety channel and review system factors|report|system", "Care team|Clinical ethics|an unauthorized visitor requests private information|Protect confidentiality and check authorization before disclosing information|confidentiality|authorization", "Care team|Shared decisions|a patient does not understand an explanation|Adapt communication and check understanding before seeking consent|understanding|consent" } : new[] { "Design team|Playtesting|a level design change is proposed|Run a controlled playtest and compare completion time|playtest|time", "Engineering team|Game performance|a scene misses a performance target|Profile CPU and GPU time separately before optimizing|CPU|GPU", "Development team|Game accessibility|a warning relies on color alone|Add a distinct shape or text cue and test readability|shape|text" };
            var shared = new List<Entry>();
            foreach (var line in common)
                shared.Add(await Topic(line, care ? Who : "Editorial", care));
            foreach (var line in (care ? Medical : Games).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var name = line.Split('|')[0];
                var job = await Add("Profession", name, industry.Id);
                var role = await Add("Role", name, job.Id);
                var primary = await Topic(line, care ? (name == "Registered Nurse" ? Nmc : name is "Physiotherapist" or "Radiology Technician" ? Hcpc : Who) : "Editorial", care);
                int weight = 100;
                foreach (var sk in shared.Prepend(primary))
                {
                    db.Add(new Requirement { RoleId = role.Id, SkillId = sk.Id, Importance = weight, Category = weight == 100 ? "Core" : "Recommended" });
                    weight -= 10;
                }
            }
        }
        var software = catalog.First(x => x.Kind == "Profession" && x.Name == "Software Engineer");
        foreach (var line in new[] { "Technical Lead|Leadership|System Design|C#", "Solution Architect|System Design|Cloud|REST APIs", "Engineering Manager|Leadership|Project Management|Communication", "Cloud Application Developer|Cloud|Azure|Docker", "Full Stack AI Engineer|Python|Angular|REST APIs", "Forward Deployed Engineer|Communication|Python|System Design" })
        {
            var fields = line.Split('|');
            var role = await Add("Role", fields[0], software.Id);
            foreach (var item in fields.Skip(1))
            {
                var skill = catalog.Find(x => x.Kind == "Skill" && x.Name == item);
                if (skill != null && !await db.Requirements.AnyAsync(r => r.RoleId == role.Id && r.SkillId == skill.Id))
                    db.Add(new Requirement { SkillId = skill.Id, RoleId = role.Id, Importance = 85, Category = "Core" });
            }
        }
        await Add("Reward", "Midnight theme", null, "50");
        await Add("Reward", "Scholar badge", null, "100");
        await Add("Release", "V3 installed", null, "{}");
    }
}
