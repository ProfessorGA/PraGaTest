using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using static Forge.Access;
namespace Forge;

public record Assistance(string Id,string Action,string Value,string Reason,string Password,bool Verified);
public static class Support
{
 public static async Task Lock(Db db,string id)=> await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({id}))");
 public static async Task Clear(Db db,string id)=>await db.Files.Where(x=>x.MemberId==id&&x.Kind=="Recovery").ExecuteDeleteAsync();
 public static bool Valid(StudyFile? row,DateTime now)=>row!=null&&(row.Key!="operator"||row.Updated>now.AddMinutes(-15));
 public static void Map(RouteGroupBuilder api){
 api.MapPost("/admin/support",async (Assistance input,Db db,UserManager<Member> users,SignInManager<Member> sign,ClaimsPrincipal actor,Presence presence)=>{
  var reason=input.Reason;
  Check(new[]{"Identity correction","Lost access","Display correction","Security request"}.Contains(reason)&&input.Verified,"Confirm identity and select a support reason.");
  Check(new[]{"Display","Username","Email","Reset","Unlock","Revoke"}.Contains(input.Action)&&Guid.TryParse(input.Id,out _)&&input.Password.Length<=200,"Check support action.");
  var admin=(await users.FindByIdAsync(actor.Uid()))!;
  var audit=new Audit{Actor=admin.Id,Action=$"Support {input.Action} subject {input.Id} · {reason} · denied"};
  db.Add(audit);await db.SaveChangesAsync();
  Check((await sign.CheckPasswordSignInAsync(admin,input.Password,true)).Succeeded,"Administrator reauthentication failed.");
  await using var tx=await db.Database.BeginTransactionAsync();
  await Lock(db,"support/"+input.Id);
  var m=await users.FindByIdAsync(input.Id);
  Check(m!=null&&m.Id!=admin.Id&&!m.Demo&&!await db.UserRoles.AnyAsync(x=>x.UserId==input.Id),"Protected or unavailable account.");
  var id=m!.Id;var value=input.Value.Trim();
  void Ok(IdentityResult r)=>Check(r.Succeeded,"That login is unavailable or invalid.");
  string? code=null;
  string mask(string? v)=>string.IsNullOrEmpty(v)?"—":v[..1]+"***";
  string change="";
  switch(input.Action){
   case "Display":
    Check(value.Length is >=2 and <=50,"Use 2–50 characters.");
    var p=await db.Profiles.SingleOrDefaultAsync(x=>x.MemberId==id)??throw new InvalidInput("Complete onboarding first.");
    change=mask(p.Alias)+" → "+mask(value);p.Alias=value;break;
   case "Username":
   case "Email":
    bool email=input.Action=="Email";
    Check(email?value.Length<=200&&MailAddress.TryCreate(value,out var a)&&a.Address==value&&value.Contains('@'):Regex.IsMatch(value,@"^[A-Za-z0-9][A-Za-z0-9_.-]{2,49}$"),"Enter a valid email or a 3–50 character username without @.");
    var normalized=users.NormalizeName(value);
    Check(!await db.Users.AnyAsync(x=>x.Id!=id&&(x.NormalizedUserName==normalized||x.NormalizedEmail==normalized)),"Login already in use.");
    if(email){
      change=mask(m.Email)+" → "+mask(value);
      var same=m.NormalizedEmail==m.NormalizedUserName;
      Ok(await users.SetEmailAsync(m,value));
      if(same)Ok(await users.SetUserNameAsync(m,value));
    }else{change=mask(m.UserName)+" → "+mask(value);Ok(await users.SetUserNameAsync(m,value));}
    await Clear(db,id);Ok(await users.UpdateSecurityStampAsync(m));break;
   case "Reset":
    Check(!m.Suspended&&m.Approval!="Rejected","Restore account access separately first.");
    Ok(await users.UpdateSecurityStampAsync(m));
    await db.Files.Where(x=>x.MemberId==id&&x.Kind=="Recovery"&&x.Key=="operator").ExecuteDeleteAsync();
    code="PT-"+Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    db.Add(new StudyFile{MemberId=id,Kind="Recovery",Key="operator",Updated=DateTime.UtcNow,Data=users.PasswordHasher.HashPassword(m,code)});break;
   case "Unlock":Ok(await users.SetLockoutEndDateAsync(m,null));Ok(await users.ResetAccessFailedCountAsync(m));break;
  }
  if(input.Action is "Username" or "Email" or "Reset" or "Revoke")await Sessions.Close(db,id,null,presence);
  db.Add(new Notice{MemberId=id,Title="Account support · "+input.Action+" · Contact support if unexpected.",Route="settings"});
  audit.Action=audit.Action.Replace("denied","completed "+change);
  await db.SaveChangesAsync();await tx.CommitAsync();
  return Results.Ok(new{code});
 }).RequireAuthorization(p=>p.RequireRole("Admin")).RequireRateLimiting("generate");
 }
}
