using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using static Forge.Access;
namespace Forge;
public static class CatalogV4{
 const string Roles="""
Business|Business Analyst|Requirements elicitation,User stories,Acceptance criteria,BPMN,UML,SQL,Excel,Power BI,Jira,UAT|A customer requests a partial refund twice.|Define refund limits, duplicate handling and observable acceptance tests with the customer|Reject every repeat visit even when the first refund failed
Business|Project Coordinator|Scheduling,Dependencies,Meeting minutes,Action tracking,RAID logs,Jira,Excel,Status reporting|A supplier dependency is five days late.|Confirm the owner and critical path, replan dependent milestones and agree a next update|Move every milestone by five days without checking dependency slack
Business|Project Manager|Scope,Delivery,Agile,Scrum,Budgeting,Estimation,Resource planning,Risk,Change control|A new feature is requested with a fixed deadline.|Compare scope, cost and timeline options and record the sponsor's decision|Commit the team before estimating the impact
Customer Service|Customer Support|Empathy,CRM,Zendesk,Ticket handling,Escalation,SLA,CSAT,Written responses|A repeat complaint is nearing its service deadline.|Acknowledge prior contacts, escalate with the timeline and confirm the next update|Close and reopen the case to reset its service timer
Information Technology|Technical Support|HTTP,DNS,Networking,Logs,Windows,Linux,SQL,API troubleshooting,Incident triage|Some clients intermittently fail to reach a service.|Correlate timestamps with sanitized resolution, connection and HTTP logs|Restart the database before gathering affected request details
Design|UI/UX Designer|Figma,User research,Wireframes,Prototypes,Accessibility,Design systems,Usability tests,Handoff|People abandon a signup form after validation errors.|Observe completion, prototype inline recovery and retest keyboard navigation|Remove all error text and use red borders alone
Information Technology|Frontend Developer|HTML,CSS,JavaScript,TypeScript,React,Angular,Vue.js,Bootstrap,Accessibility,Performance,Testing|Typing quickly displays stale search results.|Ignore stale responses or cancel earlier requests and test reversed completion order|Only debounce keystrokes and assume requests finish in order
Information Technology|QA Engineer,Automation Engineer,SDET|Java,Selenium WebDriver,TestNG,JUnit,Cucumber,Playwright,Cypress,Postman,Newman,REST Assured,Swagger,OpenAPI,Database testing|An order request fails immediately after a database write.|Retry with the same order identifier and verify the API contract and exactly one committed record|Assert only that a retry returns a success status
Information Technology|Java Developer|Core Java,Collections,Streams,Concurrency,Spring Boot,JPA,Hibernate,Maven,Gradle,JUnit,Mockito|A list endpoint issues an extra query per row.|Measure query count, test a bounded fetch plan and assert count and results in a regression test|Load every relationship eagerly throughout the application
Information Technology|Database Tester,Database Developer|SQL Server,PostgreSQL,MySQL,Joins,Stored procedures,Reconciliation,ETL testing,Transactions,Indexing,Execution plans|Two extracts have equal row counts but different totals.|Group by business key, isolate duplicates and compare missing keys and values in both directions|Assume equal counts guarantee identical rows
Information Technology|Backend .NET Developer,Full Stack .NET Developer|C#,ASP.NET Core,Entity Framework,REST APIs,SQL Server,Angular,TypeScript,Unit Testing,Git|An order API became slower after a release.|Compare request traces and SQL timings before changing one query and repeating the same workload|Increase the timeout and report a performance gain
Information Technology|Python Developer|Python,Unit Testing,SQL,REST APIs,Git,Linux|A scheduled report duplicates rows on retry.|Make writes idempotent by report key and replay an interrupted run|Append results on every retry
Information Technology|Node.js Developer|Node.js,JavaScript,TypeScript,REST APIs,SQL,Testing|A CPU-heavy export blocks other requests.|Measure event loop delay and isolate expensive work in a bounded worker|Wrap CPU work in a resolved promise
Information Technology|Cloud Engineer,DevOps Engineer,Site Reliability Engineer|Cloud,Azure,Docker,CI/CD,Observability,Linux,Networking|A gradual rollout increases failed requests.|Compare error rates by build, pause the rollout and check rollback criteria|Promote the build because the deployment job finished
Data|Data Analyst,Data Engineer|SQL,Python,ETL testing,Excel,Power BI,Reconciliation|Two teams report different active customer counts.|Align date windows and identity rules before reconciling missing keys|Average the two counts
Data|AI/ML Engineer|Python,Model evaluation,Data quality,SQL,Testing|A model performs well offline but fails on new records.|Check for leakage and test on a time-separated holdout|Fit normalization and select features on the full dataset before evaluation
Information Technology|Mobile Developer|Kotlin,Swift,React Native,Accessibility,Performance,Testing|A mobile form loses edits on interruption.|Persist a scoped draft and test restore after process recreation|Keep all unsent changes in a view variable
Business|Product Manager|Product discovery,User stories,Estimation,User research,Power BI|An adoption metric improves while support tickets double.|Compare cohort outcomes and support burden against a guardrail|Use adoption alone to justify rollout
Design|UX Researcher|User research,Usability tests,Prototypes,Accessibility,Consent|Only experienced participants finish a new task.|Recruit representative novices and record unassisted task completion|Train all participants before measuring discoverability
Operations|Operations Manager|Scheduling,Resource planning,Excel,Risk,Process mapping|Queues grow despite adequate daily capacity.|Compare arrival peaks to staffing and trial a revised schedule|Use only the average daily queue
Logistics|Logistics Coordinator|Scheduling,Inventory,Dependencies,Excel,Reconciliation|A delivery misses its onward connection.|Check alternate routes and agree a revised arrival time with affected teams|Leave the original arrival estimate unchanged
Education|Teacher|Lesson planning,Assessment design,Accessibility,Written responses|Learners can recall rules but cannot apply them.|Introduce a worked example and assess transfer on a fresh scenario|Repeat the same recall test as proof of transfer
Manufacturing|Quality Engineer|Process control,Root cause analysis,Risk,Excel|A batch contains out-of-tolerance dimensions.|Follow the containment procedure, verify measurement and trace the process change|Accept the batch based on average dimension
Human Resources|HR Specialist|Recruitment,Onboarding,Consent,Written responses,Excel|Interviewers disagree on a candidate example.|Use job-related criteria and compare documented evidence against the same rubric|Change criteria after reading candidate names
Finance|Financial Analyst|Excel,Power BI,Reconciliation,Financial Reporting|Forecast totals changed after a data import.|Reconcile source totals, periods and duplicate keys before publishing|Overwrite the total to match expectations
Marketing|Marketing Analyst|SEO,Google Ads,Excel,Power BI,User research|Two channels claim the same conversion.|Deduplicate conversion identifiers and document the attribution window|Count each attribution as a separate sale
Information Technology|Systems Programmer|C,C++,Rust,Go,Testing,Performance|A performance change decreases throughput under contention.|Measure contention and compare small and large workloads with identical inputs|Infer concurrency performance from one single-threaded run
""";
 const string Facts="""
Requirements elicitation|Ask for one normal example and one exception before defining scope
User stories|State who needs the outcome, what they need and why
Acceptance criteria|Define a specific input and an observable result including a boundary
BPMN|Use a gateway to show alternative paths through a process
UML|Use a sequence diagram to show messages exchanged over time
SQL|Use a left join and check for missing matches before comparing values
Excel|Use a pivot table to reconcile grouped totals against the source
Power BI|Verify filter context before comparing a measure across reports
Jira|Link the blocking issue to the dependent work and record ownership
UAT|Have a business user exercise the acceptance criteria on representative data
Scheduling|Compute the critical path and available slack before moving delivery dates
Dependencies|Check predecessor completion before scheduling the next activity
Meeting minutes|Record decisions, assigned owners and due dates
Action tracking|Review unresolved commitments with the named owner
RAID logs|Classify risks, assumptions, issues and dependencies with owners
Status reporting|State progress against plan, material risks and decisions needed
Scope|Agree which outcome is excluded when priorities change
Delivery|Verify acceptance and operational handover before closing work
Agile|Use short feedback cycles to adapt the next increment
Scrum|Review progress toward the Sprint Goal and adapt the plan
Budgeting|Compare committed costs plus remaining estimates to approved funds
Estimation|Record uncertainty and assumptions alongside an estimate
Resource planning|Check capacity against concurrent commitments
Risk|Estimate likelihood and impact and assign a mitigation owner
Change control|Record approval and update the baseline after assessing impact
Empathy|Acknowledge the specific effect on the customer before proposing next steps
CRM|Review the authorized interaction history before replying
Zendesk|Route a ticket with context, priority and an assigned group
Ticket handling|Record the impact and next action before transferring ownership
Escalation|Provide the impact, prior actions and a clear decision request
SLA|Check the applicable response target against the service clock
CSAT|Report satisfied responses with the total response count
Written responses|Lead with the requested action and a concrete next update
HTTP|Distinguish a successful transport connection from the HTTP response status
DNS|Check the resolved address and cache lifetime against the expected record
Networking|Separate resolution, connection and application timings
Logs|Correlate sanitized events by request identifier and timestamp
Windows|Compare application event timestamps with service status
Linux|Check resource pressure and service logs for the same time range
API troubleshooting|Compare the observed status and response body against the contract
Incident triage|Prioritize based on affected users, severity and available workarounds
Figma|Reuse component instances for consistent states and variants
User research|Use non-leading questions and collect concrete examples
Wireframes|Validate hierarchy and flow before refining surface details
Prototypes|Observe whether the intended interaction works without prompting
Accessibility|Test keyboard navigation, focus visibility and accessible names
Design systems|Document reusable component states and design tokens
Usability tests|Record task completion and errors without coaching
Handoff|Specify loading, empty, success and error states with acceptance criteria
HTML|Use native semantics for interactive controls
CSS|Check specificity, inheritance and computed values in the cascade
JavaScript|Use a request identifier to ignore stale asynchronous results
TypeScript|Narrow an unknown value before accessing its properties
React|Use stable keys when rendering a list that may reorder
Vue.js|Use a computed property for derived reactive values
Bootstrap|Check the responsive grid at the configured breakpoints
Performance|Compare latency percentiles under a repeatable workload
Testing|Include boundary, normal and error cases with explicit expected results
Java|Use equals to compare the content of two independent strings
Selenium WebDriver|Wait for the specific element state that enables the next action
TestNG|Use a data provider to exercise one test with multiple argument sets
JUnit|Use parameterized tests for multiple input and expected result pairs
Cucumber|Describe a scenario with Given, When and Then steps
Playwright|Use role-based locators and retrying assertions on visible behavior
Cypress|Use retryable queries and assertions instead of fixed sleeps
Postman|Check response status and required body fields in a collection test
Newman|Run a Postman collection from the command line in CI
REST Assured|Assert HTTP response fields in a Java API test
Swagger|Use Swagger UI to interact with an API described by an OpenAPI document
OpenAPI|Describe paths, operations, schemas and response codes in a contract
Database testing|Verify persisted state as well as the API response on retries
Core Java|Implement matching hashCode and equals for value keys
Collections|Choose a set when the requirement is unique elements
Streams|Use a terminal operation to evaluate a lazy pipeline
Concurrency|Make the complete check-and-update operation atomic
Spring Boot|Check the active profile and configuration source before diagnosing overrides
JPA|Inspect generated queries before adjusting relationship fetch strategy
Hibernate|Count SQL statements as collection size grows to detect N plus one loading
Maven|Check the effective dependency tree for conflicting transitive versions
Gradle|Inspect task dependencies and inputs before diagnosing cache reuse
Mockito|Verify interactions at an external boundary while asserting the returned result
PostgreSQL|Inspect the query plan and compare estimated rows with representative data
MySQL|Inspect the chosen key and access path using EXPLAIN
Joins|Check key uniqueness on each side before summing joined rows
Stored procedures|Test input parameters, expected output and failure rollback
Reconciliation|Compare missing, extra, duplicate and changed keys separately
ETL testing|Check source to target counts, rejected records and transformation rules
Transactions|Group dependent writes so a failed operation can roll back as a unit
Indexing|Compare read benefits with storage and write overhead
Execution plans|Inspect row estimates, join choices and scans for the slow operation
Python|Use a context manager to guarantee file cleanup
Git|Review staged changes before committing a focused change
Azure|Check deployment health alongside application telemetry
Entity Framework|Project only the needed columns and inspect the resulting SQL
CI/CD|Gate promotion on repeatable checks and a tested rollback path
Unit Testing|Isolate one behavior with explicit inputs and expected outputs
Leadership|Make decision ownership and escalation criteria clear
Project Management|Track scope and schedule baselines alongside open risks
Node.js|Move sustained CPU work off the event loop
Observability|Connect traces, logs and metrics using request context
Model evaluation|Evaluate on examples held separate from training
Data quality|Check missing values, duplicate keys and allowed ranges
Kotlin|Handle nullable values explicitly before accessing properties
Swift|Unwrap optional values safely before use
React Native|Check layout and interaction on both target platforms
Product discovery|Test the riskiest assumption with prospective users first
Consent|Explain the purpose and record a voluntary decision
Process mapping|Show handoffs and waiting time between steps
Inventory|Compare physical counts with recorded movements by item
Lesson planning|Align a measurable objective with a learning task and check
Assessment design|Use an unseen example to assess transfer
Process control|Investigate a sustained process shift before changing control limits
Root cause analysis|Test an alternative explanation using independent observations
Recruitment|Use consistent job-related questions and documented criteria
Onboarding|Confirm access and support ownership before the first independent task
C|Check array bounds before indexing a buffer
C++|Use scope-based ownership to manage resource lifetime
Rust|Check ownership and borrowing before extending a reference lifetime
Go|Check returned errors before using the result
""";
 public static bool Mentions(string text,string skill){
   var term=skill.ToLowerInvariant() switch{
    "vue.js"=>@"vue(?:\.js)?","frontend developer"=>@"front[ -]?end developer","react"=>@"react(?![ -]+native)","react native"=>@"react[ -]+native",
    "core java"=>@"core java|java","c#"=>@"c#|c sharp","selenium webdriver"=>@"selenium(?: webdriver)?","rest assured"=>@"rest[ -]?assured",_=>Regex.Escape(skill)};
   return Regex.IsMatch(text,@"(?<![\p{L}0-9+#])(?:"+term+@")(?![\p{L}0-9+#])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
 }
 public static async Task Install(Db db){
  if(!await db.Catalog.AnyAsync(x=>x.Kind=="Release"&&x.Name=="V4 labs")){
   foreach(var name in new[]{"Programming logic","API validation","SQL reconciliation"}){
      var entry=await db.Catalog.FirstOrDefaultAsync(x=>x.Kind=="Skill"&&x.Name==name);
      if(entry==null){entry=new Entry{Kind="Skill",Name=name};db.Add(entry);await db.SaveChangesAsync();}
      string[] tasks=name=="API validation"?["API design"]:name=="SQL reconciliation"?["Database queries"]:["Algorithms","Debugging","Refactoring"];
      foreach(var task in tasks)db.Add(Runner.Assignment(entry.Id,task));
   }
   db.Add(new Entry{Kind="Release",Name="V4 labs"});await db.SaveChangesAsync();
  }
  if(await db.Catalog.AnyAsync(x=>x.Kind=="Release"&&x.Name=="V4 evidence library"))return;
  var installed=await db.Catalog.AnyAsync(x=>x.Kind=="Release"&&x.Name=="V4 installed");
  var catalog=(await db.Catalog.ToListAsync()).ToDictionary(x=>(x.Kind,x.Name));
  Entry Add(string kind,string name,int? parent=null,string details=""){
    if(catalog.TryGetValue((kind,name),out var found))return found;
    var row=new Entry{Kind=kind,Name=name,ParentId=parent,Details=details};db.Add(row);catalog[(kind,name)]=row;return row;
  }
  var tracks=Roles.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('|')).ToArray();
  var facts=Facts.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('|')).ToDictionary(x=>x[0],x=>x[1]);
  foreach(var row in tracks){
    Add("Industry",row[0]);
    foreach(var name in row[2].Split(','))Add("Skill",name,null,facts.GetValueOrDefault(name,""));
  }
  await db.SaveChangesAsync();
  foreach(var row in tracks)foreach(var job in row[1].Split(','))Add("Profession",job,Add("Industry",row[0]).Id);
  await db.SaveChangesAsync();
  foreach(var row in tracks)foreach(var job in row[1].Split(',')){
    var parent=Add("Profession",job).Id;
    Add("Role",job,parent);if(!job.Contains("Manager"))Add("Role","Senior "+job,parent);
  }
  await db.SaveChangesAsync();
  var maps=(await db.Requirements.Where(x=>x.ResearchId==null).ToListAsync()).Select(x=>(x.RoleId,x.SkillId)).ToHashSet();
  var bank=await db.Questions.Where(x=>x.OwnerId==null).ToListAsync();
  var known=bank.Select(x=>x.Prompt).ToHashSet();
  foreach(var row in tracks)foreach(var job in row[1].Split(',')){
   foreach(var role in catalog.Values.Where(x=>x.Kind=="Role"&&x.ParentId==Add("Profession",job).Id)){
    int i=0;
    foreach(var name in row[2].Split(',')){
      var skill=Add("Skill",name);
      if(maps.Add((role.Id,skill.Id)))db.Add(new Requirement{RoleId=role.Id,SkillId=skill.Id,Importance=Math.Max(50,100-i*4),Category=i<3?"Core":"Recommended"});
      i++;
    }
   }
  }
  foreach(var sk in catalog.Values.Where(x=>x.Kind=="Skill"&&x.Enabled&&maps.Any(m=>m.SkillId==x.Id)).ToArray()){
    var track=tracks.FirstOrDefault(row=>row[2].Split(',').Contains(sk.Name));
    var original=bank.FirstOrDefault(x=>x.SkillId==sk.Id&&x.Format=="Single choice"&&x.Enabled);
    var fact=facts.GetValueOrDefault(sk.Name)??original?.Answer;
    if(string.IsNullOrWhiteSpace(fact))continue;
    var situation=track?[3]??original?.Prompt??"A team must validate a change.";
    var action=track?[4]??fact;
    var source=original?.Source??"PraGa editorial review · fundamentals v4";
    void CreateTask(string format,string prompt,string yes,string no,string why,string key,string competency,string difficulty="",int level=0){
      if(!known.Add(prompt))return;
      var practical=competency=="Applied";
      db.Add(new Item{SkillId=sk.Id,Family=sk.Id+"-"+key,Format=format,Competency=competency,MinimumLevel=level,Difficulty=difficulty!=""?difficulty:practical?"Advanced":"Intermediate",Source=source,Prompt=prompt,Answer=yes,Options=new[]{yes,no,"Treat the absence of complaints as proof of success"}.Json(),Explanation=why+" The alternative “"+no+"” omits a required check. Silence does not establish success.",Rubric="Check the decision against the stated constraint. An equivalent approach must demonstrate the same outcome. Only the listed best answer earns selection credit."});
    }
    if(original==null)CreateTask("Single choice","Which practice directly supports "+sk.Name+"?",fact,"Choose a tool before checking the requirement",fact+".","foundation","Knowledge");
    CreateTask("Scenario",sk.Name+" · "+situation+" Which decision addresses the immediate risk?",action,track?[5]??"Postpone verification until the next incident",action+".","decision","Applied");
    CreateTask("Practical",sk.Name+" · "+situation+" Select the acceptance test that would give reproducible evidence.","Document a starting case, apply the change and test the expected outcome and an exception","Record only that the change was deployed","Use comparable inputs and observable results. "+action+".","validation","Applied");
    CreateTask("Written","Interview · Explain the outcome of work involving "+sk.Name+". Which claim can a reviewer check?","Describe my contribution, the evidence used and the observed result with its limits","Claim an improvement without showing the baseline","An interviewer can verify the decision and supporting evidence. "+fact+".","communication","Interview");
    string prefix=sk.Name+" · ";
    CreateTask("Single choice",prefix+"You are practising on a small example. What should you try first?",fact,"Copy a completed example without checking how it works",fact+". Try a small example and predict its outcome.","foundation","Knowledge","Beginner");
    CreateTask("Single choice",prefix+"How can you demonstrate this principle to a teammate? "+fact+".","Show an example and a counterexample, then explain which condition changes the outcome","Show only a successful example and leave the conditions implicit","Contrasting cases identify the boundary of the rule.","boundary","Knowledge","Beginner");
    CreateTask("Single choice",prefix+"A report says a change worked. Which evidence makes the comparison fair? "+situation,"Use matching inputs, state the baseline and isolate the change","Compare the busiest day before with the quietest day after","A change in the sample can explain a different result.","comparison","Knowledge");
    CreateTask("Scenario",prefix+"A colleague cannot reproduce your result. "+situation+" What is your first check?","Compare the steps, inputs and environment against the original example","Discard the second result if the first one was successful","Reproducing the difference helps isolate its cause. "+fact+".","reproduce","Applied","Beginner",1);
    CreateTask("Practical",prefix+"You are learning to apply this guidance. "+fact+". Which practice record will help you check your work?","List the input, expected result and actual result for one example","Record the time spent and the number of attempts","The difference between the expected and actual result guides your next step.","example","Applied","Beginner",1);
    CreateTask("Scenario",prefix+situation+" The overall result improved, but a smaller group reports failures. What do you do?","Separate affected cases and compare them with similar unaffected cases before broadening the change","Expand immediately because the overall average improved","Averages can hide a regression in a smaller group. "+action+".","subgroup","Applied","Advanced");
    CreateTask("Practical",prefix+situation+" Decide when to stop a limited trial.","Define a failure threshold, an accountable owner and a reversible fallback before starting","Agree on the threshold only after seeing the outcome","Predefined criteria reduce hindsight bias. "+action+".","fallback","Applied","Advanced");
    CreateTask("Written",prefix+"An interviewer asks whether your conclusion generalizes. Which explanation is defensible?","Name the conditions tested, uncertainty and a further check","Guarantee the same outcome for every future case","State the scope of the evidence and what remains unknown. "+fact+".","limits","Interview");
    if(track!=null&&!installed){
      db.Add(new Item{SkillId=sk.Id,Format="Practical",Difficulty="Advanced",Prompt=sk.Name+" · "+situation+" Write a plan, an alternative and a stakeholder update. Include a test for failure.",Answer=Study.Keywords(action),Explanation=action+". Compare alternatives, communicate trade-offs and verify the result.",Source=source,Rubric="Check the cause, alternatives, owner, validation and next update."});
      Add("Article",sk.Name+" · field guide",sk.Id,fact+". "+situation+" "+action+".|Editorial");
    }
  }
  Add("Release","V4 installed");Add("Release","V4 evidence library");
  await db.SaveChangesAsync();
 }
 public record Coverage(int Id,string Role,int Skills,int Families,int Applied,int Interviews,bool Ready);
 public static async Task<Coverage[]> Report(Db db,int includeRole=0){
   var roles=await db.Catalog.Where(x=>x.Kind=="Role"&&(x.Enabled||x.Id==includeRole)).ToListAsync();
   var maps=(await db.Requirements.Where(x=>x.ResearchId==null&&db.Catalog.Any(c=>c.Id==x.SkillId&&c.Enabled)).ToListAsync()).ToLookup(x=>x.RoleId);
   var bank=(await db.Questions.Where(q=>q.Enabled&&q.OwnerId==null&&!q.Source.StartsWith("AI draft")&&q.Answer!=""&&q.Explanation!="").ToListAsync()).ToLookup(q=>q.SkillId);
   return roles.Select(r=>{
     var ids=maps[r.Id].Select(x=>x.SkillId).ToArray();
     var items=ids.SelectMany(i=>bank[i]).ToList();
     var n=items.Select(Measurement.Family).Distinct().Count();
     int p=items.Count(x=>x.Format=="Practical"),t=items.Count(x=>x.Format=="Written");
     return new Coverage(r.Id,r.Name,ids.Length,n,p,t,n>=10&&p>0&&t>0&&ids.Any(i=>bank[i].Any(q=>q.Format=="Single choice")));
   }).ToArray();
 }
}
