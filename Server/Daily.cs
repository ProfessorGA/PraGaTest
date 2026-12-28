using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Channels;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using static Forge.Access;
namespace Forge;

public class Daily(IServiceScopeFactory scopes,ILogger<Daily> log):BackgroundService{
 readonly Channel<string> queue=Channel.CreateBounded<string>(256);
 readonly System.Collections.Concurrent.ConcurrentDictionary<string,DateTime> seen=new();
 public void Wake(string id){
    if(seen.GetValueOrDefault(id)>DateTime.UtcNow)return;
    if(queue.Writer.TryWrite(id))seen[id]=DateTime.UtcNow.AddMinutes(5);
 }
 public static string? Region(string location,string home,string? configured){
   string l=location.ToLowerInvariant().Trim();
   if(new[]{"bengaluru","bangalore","mumbai","chennai","kochi","delhi","hyderabad","pune","india","kerala"}.Any(l.Contains))return "in";
   if(l.Contains("london")||l.Contains("united kingdom"))return "gb";
   if(l.Contains("new york")||l.Contains("united states")||l.Contains("san francisco"))return "us";
   if(l.Contains("singapore"))return "sg";
   if(l=="remote"||l=="")return home.ToLowerInvariant().Trim() switch{"india"=>"in","uk" or "united kingdom"=>"gb","usa" or "united states"=>"us",_=>null};
   return configured?.ToLowerInvariant() switch{"in"=>"in","gb"=>"gb","us" when string.IsNullOrEmpty(home)||home=="United States"||home=="USA"=>"us",_=>null};
 }
 public static string Digest(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 public static async Task Refresh(Db db,Mentor ai,Goal g,Bio p,string zone,bool forced=false){
   var now=DateTime.UtcNow;
   var date=Platform.Date(now,zone);
   var key="daily/"+g.Id+"/"+date.ToString("yyyyMMdd");
   await using var tx=await db.Database.BeginTransactionAsync();
   await Support.Lock(db,key);
   var checkpoint=await db.Publications.SingleOrDefaultAsync(x=>x.Key==key);
   if(checkpoint!=null&&!forced&&(checkpoint.Status!="Retry"||checkpoint.Updated>now.AddHours(-1)))return;
   var source="Editorial";
   if(ai.Jobs&&p.Consent&&(await db.Config()).Market&&ai.Region(g,p)!=null){
     var shared="market/"+Digest(new{g.RoleId,g.LevelId,place=g.Location.ToLowerInvariant().Trim(),market=ai.Region(g,p),p.Language,date}.Json());
     await Support.Lock(db,shared);
     var feed=await db.Publications.SingleOrDefaultAsync(x=>x.Key==shared);
     if(feed==null){
       await ai.ResearchGoal(g,p);
       var snapshot=await db.MarketHistory.Where(x=>x.GoalId==g.Id&&x.Created>=now).OrderByDescending(x=>x.Id).FirstOrDefaultAsync();
       if(snapshot!=null){db.Add(new Publication{Key=shared,Status="Validated listing metadata",Data=snapshot.References});source="Live";}else source="Retry";
     }else{
       if(!await db.MarketHistory.AnyAsync(x=>x.GoalId==g.Id&&x.References==feed.Data))db.Add(new Research{GoalId=g.Id,Source="Adzuna · regional cache",References=feed.Data});
       source="Cached";
     }
   }
   if(checkpoint==null){checkpoint=new(){Key=key};db.Add(checkpoint);}
   checkpoint.Status=source;checkpoint.Updated=now;checkpoint.Data=new{g.RoleId,g.LevelId,date,version=Measurement.Version,region=ai.Region(g,p)}.Json();
   await db.SaveChangesAsync();await tx.CommitAsync();
 }
 protected override async Task ExecuteAsync(CancellationToken stop){
  await Task.Yield();
  while(!stop.IsCancellationRequested){
   try{
    using var timer=CancellationTokenSource.CreateLinkedTokenSource(stop);timer.CancelAfter(TimeSpan.FromMinutes(10));
    string? id=null;
    try{id=await queue.Reader.ReadAsync(timer.Token);}catch(OperationCanceledException)when(!stop.IsCancellationRequested){}
    using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<Db>();
    var goals=await (from g in db.Goals join p in db.Profiles on g.MemberId equals p.MemberId where g.Active&&(id==null||p.MemberId==id)&&!p.Member!.Suspended&&!p.Member.Demo&&p.Member.Approval!="Rejected" select new{g,p,p.Member!.Zone}).ToListAsync(stop);
    foreach(var x in goals)await Refresh(db,scope.ServiceProvider.GetRequiredService<Mentor>(),x.g,x.p,x.Zone);
   }catch(Exception ex)when(!stop.IsCancellationRequested){log.LogWarning("Daily refresh deferred {Reason}",ex.GetType().Name);await Task.Delay(5000,stop);}
  }
 }
 public static void Map(RouteGroupBuilder api){
  var group=api.MapGroup("/admin").RequireAuthorization(x=>x.RequireRole("Admin"));
  group.MapGet("/publication",async(Db db,Mentor ai)=>{
   var work=await db.Publications.Where(x=>x.Key.StartsWith("daily/")&&x.Created>DateTime.UtcNow.AddDays(-7)).Select(x=>new{x.Status,x.Updated,x.Data}).ToArrayAsync();
   var budget=await db.Config();
   return new{ai.Jobs,ai.Available,ai.Sandbox,budget.TokensPerDay,last=work.Where(x=>x.Status is "Live" or "Cached").Max(x=>(DateTime?)x.Updated),retry=work.Count(x=>x.Status=="Retry"),affected=work.Select(x=>x.Data.As<System.Text.Json.JsonElement>().GetProperty("roleId").GetInt32()).Distinct(),pending=await db.Questions.CountAsync(q=>q.Source.StartsWith("AI draft")&&!q.Enabled),failures=await db.Usage.CountAsync(x=>x.Created>DateTime.UtcNow.AddDays(-1)&&!x.Success)};
  });
  group.MapPost("/retry",async(Db db,Daily daily,Mentor ai,ClaimsPrincipal actor)=>{
    await db.Publications.Where(x=>x.Status=="Retry").ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Updated,DateTime.UnixEpoch));
    foreach(var id in await db.Goals.Where(g=>g.Active).Select(g=>g.MemberId).ToListAsync())daily.Wake(id);
    Platform.Audit(db,actor,"Retried due feeds");await db.SaveChangesAsync();await ai.Feeds();
  }).RequireRateLimiting("generate");
 }
}
