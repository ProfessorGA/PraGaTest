using Microsoft.EntityFrameworkCore;
namespace Forge;

public record Observation(int Skill,int Session,DateTime At,string Family,string Competency,int Score,bool Applied,bool Practical);
public record Proficiency(string Status,int? Estimate,bool Sufficient,int Tasks,int Sessions,int Dates,int Applied,int Correct,bool Retained,int Sampled,DateTime? Last,string[] Missing,int Older,int? Delta);
public record Ratio(double Numerator,double Denominator){
 public int? Percent=>Denominator>0?(int)Math.Round(100*Numerator/Denominator,MidpointRounding.AwayFromZero):null;
}
public record Outcome(string Version,DateTime At,int Days,int Assessments,Ratio Accuracy,Ratio Coverage,Ratio Attainment,int? Readiness,int? Knowledge,int? Applied,int? Interview,string[] Missing,int Legacy);
public static class Measurement{
 public const string Version="4.0";
 public static bool Eligible(string basis)=>basis is "Reviewed" or "Isolated tests";
 public static Ratio Accuracy(IEnumerable<Attempt> attempts)=>new(attempts.Sum(a=>a.Correct),attempts.Sum(a=>a.Evaluated));
 public static string Family(Item q)=>string.IsNullOrWhiteSpace(q.Family)?"item-"+q.Id:q.Family;
 static double? Weighted(IEnumerable<(double? value,int weight)> pairs){
   var found=pairs.Where(x=>x.value!=null&&x.weight>0).ToList();
   return found.Count==0?null:found.Sum(x=>x.value!.Value*x.weight)/found.Sum(x=>x.weight);
 }
 static int? Display(double? n)=>n.HasValue?(int)Math.Round(n.Value,MidpointRounding.AwayFromZero):null;
 static int[] Weights(Rules r)=>[r.Weights[0]+r.Weights[3],r.Weights[1]+r.Weights[2]+r.Weights[4],r.Weights[5]];
 static int Part(Observation x)=>x.Competency=="Interview"?2:x.Applied?1:0;
 static Observation[] Independent(IEnumerable<Observation> rows,DateTime now,Rules rules,out bool retained){
   retained=false;var selected=new List<Observation>();
   foreach(var family in rows.Where(x=>x.At<=now&&x.At>=now.AddDays(-rules.WindowDays)).GroupBy(x=>(x.Skill,x.Family))){
    Observation? last=null;DateTime? shown=null;
    foreach(var x in family.OrderBy(x=>x.At).ThenBy(x=>x.Session)){
     if(last==null||x.At>=shown!.Value.AddDays(rules.RetentionDays)){
       if(last!=null&&x.Score>=70)retained=true;last=x;
     }
     shown=x.At;
    }
    if(last!=null)selected.Add(last);
   }
   return selected.ToArray();
 }
 static double? Average(Observation[] rows,Rules rules)=>Weighted(rows.GroupBy(Part).Select(g=>((double?)g.Average(x=>x.Score),Weights(rules)[g.Key])));
 public static Proficiency Evaluate(Observation[] history,Rules rules,string zone,DateTime now){
   var rows=Independent(history,now,rules,out var retained);
   var past=Independent(history,now.AddDays(-rules.WindowDays).AddTicks(-1),rules,out _);
   var score=Average(rows,rules);
   var sessions=rows.Select(x=>x.Session).Distinct().Count();
   var dates=rows.Select(x=>Platform.Date(x.At,zone)).Distinct().Count();
   int applied=rows.Count(x=>x.Applied),sample=rows.Select(Part).Distinct().Sum(i=>Weights(rules)[i]);
   var missing=new List<string>();
   if(rows.Length<rules.RequiredTasks)missing.Add($"Complete {rules.RequiredTasks-rows.Length} more distinct tasks");
   if(sessions<2)missing.Add("Use at least two sessions");
   if(applied==0)missing.Add("Complete a target-level applied task");
   bool enough=missing.Count==0;
   string state=rows.Length==0?(history.Length>0?"Stale":"Not assessed"):!enough?"Provisional":score>=rules.Bands[0]?"Expert":score>=rules.Bands[1]?"Advanced":score>=rules.Bands[2]?"Proficient":score>=rules.Bands[3]?"Developing":"Needs Improvement";
   if(state=="Expert"){
     if(rows.Length<rules.ExpertTasks)missing.Add($"Reach {rules.ExpertTasks} task families");
     if(dates<3)missing.Add("Practise on three local dates");
     if(applied<2)missing.Add("Complete two applied tasks");
     if(sample<80)missing.Add("Sample 80% of competency weight");
     if(!retained)missing.Add($"Pass a retest after {rules.RetentionDays} days");
     if(missing.Count>0)state="Validation pending";
   }
   var previous=Average(past,rules);
   return new(state,Display(score),enough,rows.Length,sessions,dates,applied,rows.Count(x=>x.Score>=70),retained,sample,rows.Length==0?null:rows.Max(x=>x.At),missing.ToArray(),history.Count(x=>x.At<now.AddDays(-rules.WindowDays)),Display(score-previous));
 }
 public record LearnerSkill(string MemberId,int SkillId,Proficiency Proof);
 public static async Task<LearnerSkill[]> Cohort(Db db,IQueryable<Attempt> query,int skill=0){
    var rows=await (from r in db.Answers.AsNoTracking() join a in query on r.AttemptId equals a.Id
      join g in db.Goals on a.GoalId equals g.Id join m in db.Users on a.MemberId equals m.Id
      where a.Submitted!=null&&g.Active&&r.Snapshot!=""&&(r.Basis=="Reviewed"||r.Basis=="Isolated tests")&&(skill==0||r.Question.SkillId==skill)
      select new {a.MemberId,g.RoleId,m.Zone,a.Id,a.Submitted,r.Snapshot,r.Score}).ToListAsync();
    var policies=new Dictionary<int,Rules>();var now=DateTime.UtcNow;
    foreach(int role in rows.Select(x=>x.RoleId).Distinct())policies[role]=await db.Config(role);
    return rows.Select(x=>{
     var q=x.Snapshot.As<Item>();var applied=q.Competency=="Applied"||q.Format=="Coding";
     return (x.MemberId,x.RoleId,x.Zone,o:new Observation(q.SkillId,x.Id,x.Submitted!.Value,Family(q),q.Competency,x.Score,applied,applied&&(q.Format is "Practical" or "Coding")));
    }).GroupBy(x=>(x.MemberId,x.RoleId,x.Zone,x.o.Skill)).Select(g=>new LearnerSkill(g.Key.MemberId,g.Key.Skill,Evaluate(g.Select(x=>x.o).ToArray(),policies[g.Key.RoleId],g.Key.Zone,now))).ToArray();
 }
 public static async Task<object> Reconcile(Db db){
    var query=db.Sessions.Where(a=>!a.Member!.Demo&&a.Submitted!=null);
    var earned=await query.GroupBy(a=>a.MemberId).Select(g=>new{g.Key,xp=g.Sum(a=>(long)a.Xp)}).ToDictionaryAsync(x=>x.Key,x=>x.xp);
    var ledger=await db.Ledger.Where(a=>!a.Member!.Demo&&a.Amount>0).GroupBy(a=>a.MemberId).Select(g=>new{g.Key,xp=g.Sum(a=>(long)a.Amount)}).ToDictionaryAsync(x=>x.Key,x=>x.xp);
    var prior=await (from s in db.Scores join a in query on s.AttemptId equals a.Id where a.Algorithm!="4.0" orderby a.Submitted descending select new{a.GoalId,s.SkillId,s.Score}).ToListAsync();
    var distinct=prior.DistinctBy(x=>(x.GoalId,x.SkillId)).ToList();
    var current=await Cohort(db,query);
    return new{asOf=DateTime.UtcNow,algorithm=Version,authority="submitted sessions",submitted=await query.CountAsync(),earned=earned.Values.Sum(),positiveLedger=ledger.Values.Sum(),mismatches=earned.Keys.Union(ledger.Keys).Count(k=>earned.GetValueOrDefault(k)!=ledger.GetValueOrDefault(k)),legacySkills=distinct.Count,legacyAtOrAbove90=distinct.Count(x=>x.Score>=90),legacyPolicy="Retain marks without conferring a V4 band",current=current.GroupBy(x=>x.Proof.Status).ToDictionary(g=>g.Key,g=>g.Count()),xpAdjustment=0};
 }
 public static async Task<Observation[]> Read(Db db,Goal g){
    var data=await (from r in db.Answers.AsNoTracking() join a in db.Sessions on r.AttemptId equals a.Id
    where a.MemberId==g.MemberId&&a.GoalId==g.Id&&a.Submitted!=null&&(r.Basis=="Reviewed"||r.Basis=="Isolated tests")
    select new{a.Id,a.Submitted,r.Snapshot,r.Score}).ToListAsync();
    return data.Where(x=>x.Snapshot.Length>0).Select(x=>{
      var q=x.Snapshot.As<Item>();
      bool applied=q.Competency=="Applied"||q.Format=="Coding";
      return new Observation(q.SkillId,x.Id,x.Submitted!.Value,Family(q),q.Competency,x.Score,applied,applied&&(q.Format is "Practical" or "Coding"));
    }).ToArray();
 }
 public static Outcome Summary(List<Skill> skills,Observation[] observations,IEnumerable<Attempt> attempts,Rules rules,DateTime now){
    var work=attempts.Where(a=>a.Submitted!=null).ToArray();
    var total=skills.Sum(x=>x.Importance);
    var covered=skills.Where(x=>x.Proof?.Sufficient==true).ToList();
    var coverage=new Ratio(covered.Sum(x=>x.Importance),total);
    var attainment=new Ratio(covered.Where(x=>x.Score>=rules.Bands[2]).Sum(x=>x.Importance),total);
    var rows=Independent(observations.Where(o=>skills.Any(s=>s.Id==o.Skill)),now,rules,out _);
    double? Dimension(int i)=>Weighted(rows.Where(o=>Part(o)==i).GroupBy(x=>x.Skill).Select(g=>((double?)g.Average(x=>x.Score),skills.First(s=>s.Id==g.Key).Importance)));
    double?[] parts=[Dimension(0),Dimension(1),Dimension(2)];
    var measured=Weighted(parts.Select((v,i)=>(v,Weights(rules)[i])));
    var missing=skills.Where(x=>(x.Category is "Mandatory" or "Core")&&x.Proof?.Sufficient!=true).Select(x=>"Validate "+x.Name).ToList();
    if(total==0||100*coverage.Numerator<total*rules.RequiredCoverage)missing.Add("Reach "+rules.RequiredCoverage+"% evidence coverage");
    if(!rows.Any(o=>o.Practical))missing.Add("Complete a graded practical at the target level");
    return new(Version,now,rules.WindowDays,work.Length,Accuracy(work),coverage,attainment,Display(measured),Display(parts[0]),Display(parts[1]),Display(parts[2]),missing.ToArray(),work.Count(x=>x.Algorithm!=Version));
 }
}
