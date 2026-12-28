using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using static Forge.Access;
namespace Forge;
public class Milestones(IServiceScopeFactory scopes,IHubContext<BoardHub> hub){
 Work? current;
 public async Task Run(HttpContext context,RequestDelegate next){
  var path=context.Request.Path.Value??"";
  if(!Guid.TryParse(context.Request.Headers["X-Operation"],out var token)||context.User.Identity?.IsAuthenticated!=true||
    !(path is "/api/start" or "/api/coach" or "/api/compile" or "/api/resume" or "/api/refresh" || path.StartsWith("/api/finish/"))){await next(context);return;}
  current=new Work{MemberId=context.User.Uid(),Token=token,Scope=path.Split('/')[2]};
  await Step("Request received",0,0);
  try{await next(context);await Step(context.Response.StatusCode<300?"Saved and ready":"Request failed",context.Response.StatusCode<300?current.Total:current.Done,current.Total,context.Response.StatusCode<300?"Ready":"Failed");}
  catch{await Step("Processing stopped",current.Done,current.Total,"Failed");throw;}
 }
 public async Task Step(string stage,int done,int total,string status="Running",int? target=null){
   if(current==null)return;
   current.Stage=stage;current.Done=done;current.Total=total;current.Status=status;current.Updated=DateTime.UtcNow;current.Target=target??current.Target;
   using var scope=scopes.CreateScope();
   var db=scope.ServiceProvider.GetRequiredService<Db>();
   if(current.Id==0)db.Add(current);else db.Update(current);
   await db.SaveChangesAsync();
   await hub.Clients.User(current.MemberId).SendAsync("progress",View(current));
 }
 static object View(Work x)=>new{x.Token,x.Stage,x.Done,x.Total,x.Scope,x.Status,x.Updated,x.Target};
 public static void Map(RouteGroupBuilder api){
  api.MapGet("/work/{token:guid}",async(Guid token,Db db,System.Security.Claims.ClaimsPrincipal u)=>{
   var w=await db.Work.SingleOrDefaultAsync(x=>x.MemberId==u.Uid()&&x.Token==token);
   return w==null?Results.NotFound():Results.Ok(View(w));
  });
 }
}
