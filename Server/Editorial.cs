using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static Forge.Access;
namespace Forge;
public record EditRequest(int Id,int Target,string Text,string Reason,string Action,string Token);
public record Change(int Id,int? Skill=null,int? Score=null,string? Key=null);
public record Revision(int[] Roles,Change[] Before,Change[] After,int Skill,bool WasEnabled,int Question,string? OldAnswer,string? Answer);
public static class Editorial{
 public static void Map(RouteGroupBuilder api){
 api.MapPost("/admin/editorial",async(EditRequest e,Db db,ClaimsPrincipal actor)=>{
  Check(e.Reason.Trim().Length is >=5 and <=200&&e.Text.Length<=6000,"Describe the review and keep the import under 6000 characters.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var cat=await db.Catalog.Where(x=>x.Kind=="Role"||x.Kind=="Skill").ToListAsync();
  Entry Find(int id,string kind)=>cat.SingleOrDefault(x=>x.Id==id&&x.Kind==kind)??throw new InvalidInput("Unknown "+kind);
  var rows=await db.Requirements.Where(x=>x.ResearchId==null).ToListAsync();
  var affected=new HashSet<int>();var before=new List<Change>();var after=new List<Change>();var inserted=new List<Requirement>();
  int skill=0,question=0;bool enabled=false;string? oldKey=null,newKey=null;
  Publication? prior=null;bool apply=e.Token!="";
  if(e.Action=="Import"){
    foreach(var line in e.Text.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)){
     var f=line.Split(',',StringSplitOptions.TrimEntries);
     Check(f.Length==3&&int.TryParse(f[0],out _)&&int.TryParse(f[2],out _),"Expected role ID, skill, importance.");
     var role=Find(int.Parse(f[0]),"Role");
     var sk=cat.SingleOrDefault(x=>x.Kind=="Skill"&&x.Enabled&&x.Name.Equals(f[1],StringComparison.OrdinalIgnoreCase))??throw new InvalidInput("Select an existing active skill.");
     int weight=int.Parse(f[2]);Check(weight is >=1 and <=100&&!rows.Any(x=>x.SkillId==sk.Id&&x.RoleId==role.Id),"Invalid weight or duplicate mapping.");
     var map=new Requirement{RoleId=role.Id,SkillId=sk.Id,Importance=weight};inserted.Add(map);rows.Add(map);affected.Add(role.Id);
     if(apply)db.Add(map);
    }
    Check(inserted.Count is >0 and <=100,"Import 1–100 mappings.");
  }else if(e.Action is "Merge" or "Retire"){
    var sk=Find(e.Id,"Skill");skill=sk.Id;enabled=sk.Enabled;Check(enabled,"Already retired.");
    if(e.Action=="Merge")Check(e.Id!=e.Target&&Find(e.Target,"Skill").Enabled,"Select a different enabled skill.");
    foreach(var m in rows.Where(x=>x.SkillId==skill)){
      affected.Add(m.RoleId);
      if(e.Action=="Merge"&&!rows.Any(x=>x.RoleId==m.RoleId&&x.SkillId==e.Target)){
        before.Add(new(m.Id,m.SkillId));after.Add(new(m.Id,e.Target));if(apply)m.SkillId=e.Target;
      }
    }
    if(apply)sk.Enabled=false;
  }else if(e.Action=="Correct"){
    var q=await db.Questions.SingleOrDefaultAsync(x=>x.Id==e.Id&&x.OwnerId==null&&x.Format=="Single choice")??throw new InvalidInput("Select a public single-choice item.");
    Check(q.Options.As<string[]>().Contains(e.Text)&&q.Answer!=e.Text,"Choose a different listed answer.");
    question=q.Id;oldKey=q.Answer;newKey=e.Text;
  }else if(e.Action is "Rollback" or "Reverse"){
    prior=await db.Publications.SingleOrDefaultAsync(x=>x.Id==e.Id&&x.Key.StartsWith("review/")&&x.Status=="Applied")??throw new InvalidInput("Choose an applied revision.");
    var rev=prior.Data.As<Revision>();affected.UnionWith(rev.Roles);
    Check((rev.Question!=0)==(e.Action=="Reverse"),"Use Reverse for a correction or Rollback for a mapping.");
    if(rev.Question!=0){question=rev.Question;oldKey=rev.Answer;newKey=rev.OldAnswer;}
    else{
     if(rev.Skill!=0&&apply)Find(rev.Skill,"Skill").Enabled=rev.WasEnabled;
     foreach(var change in rev.After){
       var m=rows.FirstOrDefault(x=>x.Id==change.Id&&x.SkillId==change.Skill)??throw new InvalidInput("Mapping changed. Reconcile manually.");
       var original=rev.Before.FindValue(change.Id);
       if(apply){if(original==null)db.Remove(m);else m.SkillId=original.Skill!.Value;}
     }
    }
  }else throw new InvalidInput("Unknown review action.");
  if(question!=0){
    var q=await db.Questions.SingleAsync(x=>x.Id==question);Check(q.Answer==oldKey,"A newer decision exists.");
    affected.UnionWith(rows.Where(x=>x.SkillId==q.SkillId).Select(x=>x.RoleId));
    var responses=await db.Answers.Include(x=>x.Attempt).Where(x=>x.ItemId==question&&x.Attempt!.Submitted!=null&&x.Basis=="Reviewed").ToListAsync();
    foreach(var r in responses){
      var next=Scoring.GradeChoice(r.Value,newKey!);before.Add(new(r.Id,Score:r.Score));after.Add(new(r.Id,Score:next));
      if(apply){r.Score=next;r.Feedback="Reviewed correction · "+(next==100?"Correct":"See corrected answer");}
    }
    if(apply){
      q.Answer=newKey!;q.Version++;
      foreach(var a in responses.Select(x=>x.Attempt!).DistinctBy(x=>x.Id)){
        var all=await db.Answers.Where(x=>x.AttemptId==a.Id).ToListAsync();
        a.Correct=all.Count(x=>Measurement.Eligible(x.Basis)&&x.Score>=70);
        a.Accuracy=Scoring.Avg(all.Where(x=>Measurement.Eligible(x.Basis)||x.Basis=="Skipped").Select(x=>x.Score));
        var skillScore=await db.Scores.SingleOrDefaultAsync(x=>x.AttemptId==a.Id&&x.SkillId==q.SkillId);
        if(skillScore!=null)skillScore.Score=Scoring.Avg((await db.Answers.Where(x=>x.AttemptId==a.Id&&x.Question.SkillId==q.SkillId).ToListAsync()).Where(x=>Measurement.Eligible(x.Basis)).Select(x=>x.Score));
      }
    }
  }
  string summary=string.Join(", ",affected.Select(id=>Find(id,"Role").Name))+" · "+before.Count+" existing records · "+inserted.Count+" additions · XP preserved";
  var token=Daily.Digest(new{request=e with {Token=""},summary,before,after}.Json());
  if(!apply)return Results.Ok(new{summary,token});
  Check(e.Token==token,"Preview again. The impact has changed.");
  await db.SaveChangesAsync();
  if(question==0&&prior==null)Check(!(await CatalogV4.Report(db)).Any(x=>affected.Contains(x.Id)&&!x.Ready),"This change would leave a role without enough material.");
  after.AddRange(inserted.Select(x=>new Change(x.Id,x.SkillId)));
  var revision=new Publication{Key="review/"+Guid.NewGuid(),Status=prior==null?"Applied":"Reversal",Data=new Revision(affected.ToArray(),before.ToArray(),after.ToArray(),skill,enabled,question,oldKey,newKey).Json()};
  db.Add(revision);if(prior!=null)prior.Status="Reversed";await db.SaveChangesAsync();
  Platform.Audit(db,actor,$"{e.Action} revision {revision.Id} · {e.Reason}");await db.SaveChangesAsync();await tx.CommitAsync();
  return Results.Ok(new{revision=revision.Id});
 }).RequireAuthorization(x=>x.RequireRole("Admin"));
 }
 static Change? FindValue(this Change[] list,int id)=>list.FirstOrDefault(x=>x.Id==id);
}
