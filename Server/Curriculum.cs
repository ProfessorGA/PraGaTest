using Microsoft.EntityFrameworkCore;
namespace Forge;

// Each topic has an explanation, an example, a misconception and a checkpoint.
public static class Curriculum
{
    const string Rows = """
Angular|Dependency injection|Angular resolves a requested token by searching the injector hierarchy. A component provider shadows its ancestor for that component subtree.|A shopping cart shared by the whole app belongs in a root service. A scratch cart for a single product preview can be provided on that preview.|Providing a shared cart on every item creates unrelated copies.|Two sibling editors must each own a draft service. Where should it be provided?|On the editor component|Only in the root injector
Angular|Components|A component pairs a template with its own behavior. Use explicit inputs for data and outputs to announce events.|A product card accepts a product input and emits a purchase request. Its parent owns checkout.|Directly mutating parent state makes a child difficult to reuse.|How should a reusable card tell a parent about a click?|Emit an output event|Edit an unrelated global variable
Angular|Data binding|Property binding moves values into a view. Event binding sends events back to a handler.|Bind a button's disabled property to the saving state and listen for a click to submit.|A literal attribute containing false can still be present. Bind the actual boolean property.|What controls whether a save button is disabled at runtime?|Bind the disabled property to a boolean|Write a permanent disabled attribute
Angular|Services|A service can encapsulate shared behavior independently of rendering.|An order service fetches data and exposes orders to a summary and a detail component.|Duplicating request and retry logic in every component leads to inconsistent handling.|Where should shared order fetching live?|In an injected order service|In every template separately
Angular|Routing|A route associates a URL pattern with a view. Parameters identify individual resources.|A products/:id route opens a product that can be bookmarked and shared.|Reading a parameter only at construction can miss changes when a component is reused.|A reused view must react to a new route ID. What should it observe?|Changes to the route parameter map|Only the initial snapshot
Angular|RxJS|An observable models a sequence over time. switchMap unsubscribes from the previous inner subscription when a new value arrives.|A search box debounces typing and switches to the most recent search request.|Merging all requests can show older results after the latest response.|Which flattening operator is appropriate for latest-only search results?|switchMap|mergeMap without a freshness check
Angular|Signals|A signal stores reactive state. A computed signal derives a value from dependencies it reads.|Compute the total from quantities and prices instead of setting the total in each click handler.|Keeping two writable copies of the same total invites inconsistencies.|Which primitive is a good fit for a derived shopping total?|A computed signal|A separate mutable total updated by hand
Angular|Reactive forms|A form group makes field values and validation state explicit. Cross-field rules can live on the group.|A date range validator compares the start and end controls together.|Validating the end date without observing the start can leave errors stale.|Where can a date-range rule compare both controls?|A validator on their form group|A static placeholder on the end date
Angular|Change detection|OnPush components can update on new input references, local events and changes to signals read by the template.|Replace a changed product with a new object when passing it to an OnPush child.|Mutating a nested field without a notification can leave a stale display.|Which approach communicates an input change to an OnPush child?|Pass a new input reference|Silently mutate the existing object
Angular|State management|Store canonical data once. Derive filtered views from that source and the active filters.|A catalog service stores products while a computed selector exposes available products.|Maintaining several independent mutable filtered arrays creates drift.|What prevents disagreement between a full list and filtered list?|Derive the filtered view from canonical state|Manually maintain two independent lists
Angular|Rendering performance|Stable keys let a renderer preserve the relationship between a record and its DOM nodes.|Track products by unique product ID when customers sort a catalog.|Tracking by position can associate local state with the wrong row after a reorder.|Which tracking key survives sorting and insertion?|A stable unique product ID|The current row position
Angular|Application architecture|Feature boundaries group routes, views and data access that change together.|Load the reporting feature when the reporting route is requested. Keep shared UI free of report-specific dependencies.|A single common module importing every feature can increase initial work.|What helps defer a rarely used reporting feature?|A lazy route for reporting|An eager import into every screen
C#|Async and await|Awaiting an incomplete task yields control until the operation completes. Independent operations can run concurrently.|Start profile and preference requests together, then await Task.WhenAll before assembling the page.|Calling Result inside the request path ties up the calling thread.|How can independent requests finish together without blocking the thread?|Await Task.WhenAll|Block sequentially on Result
SQL Server|Query optimization|Compare actual execution plans and logical reads before and after a change. Look for mismatches between estimated and actual rows.|Test a customer ID and date index with representative customers and verify the effect on writes.|A faster result on a warmed cache alone is weak evidence of an index benefit.|What should be compared across several representative query runs?|Logical reads and execution plans|Only the first observed duration
System Design|Short links|A stable mapping converts a short identifier to a destination. Enforce unique identifiers and define how expiration works.|Store a unique short code and destination. Redirect valid codes, expire cached mappings and reject unknown codes.|Hash truncation alone does not eliminate collisions.|How can two links avoid silently overwriting the same short code?|Enforce uniqueness and retry collisions|Assume truncated hashes are unique
QA Engineer|Release review|Test changes against risk and include regression coverage.|Prioritize critical paths that share changed dependencies.|Testing only the happy path misses failure handling.|Where should regression work start?|Highest impact changed paths|Cosmetic changes only
""";
    public static async Task Install(Db db)
    {
        if (await db.Catalog.AnyAsync(x => x.Kind == "Concept"))
            return;
        var skills = await db.Catalog.Where(x => x.Kind == "Skill").ToDictionaryAsync(x => x.Name);
        foreach (var line in Rows.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var x = line.Split('|');
            if (!skills.TryGetValue(x[0] == "QA Engineer" ? "Test Design" : x[0], out var skill))
                continue;
            db.Add(new Entry { Kind = "Concept", ParentId = skill.Id, Name = x[1], Details = string.Join('|', x[2..5]) });
            db.Add(new Item { SkillId = skill.Id, Format = "Single choice", Prompt = x[5], Options = new[] { x[6], x[7] }.Json(), Answer = x[6], Explanation = x[2] + " " + x[4], Source = "Concept · " + x[1] });
        }
        db.Add(new Item { SkillId = skills["System Design"].Id, Format = "Practical", Prompt = "Design a URL shortener for a million links per day. Describe the API, storage schema, collision handling, caching, expiration and a failure test.", Answer = "redirect|unique|collision|cache|expir|test", Explanation = "Create a unique code with a uniqueness constraint and retry collisions. Store the destination and expiration, redirect only active links, and limit cache lifetime. Test a forced collision and an expired code." });
        await db.SaveChangesAsync();
    }
}
