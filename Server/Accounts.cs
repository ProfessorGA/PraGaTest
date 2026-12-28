using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Net.Mail;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;
using static Forge.Access;

namespace Forge;

public record Credentials(string Email, string Password = "", string Token = "", bool Remember = false, string FullName = "", string Confirm = "", bool Accept = false);
public record Setup(Bio Profile, Goal Goal, ClaimSkill[] Skills);
public static class Accounts
{
    public static bool IsDemo(this IConfiguration c, IWebHostEnvironment e) => e.IsDevelopment() && c.GetValue<bool>("DEMO_MODE");
    static bool MailReady(IConfiguration config, IWebHostEnvironment env) =>
        env.IsDevelopment() && config.GetValue<bool>("LocalMail") ||
        !string.IsNullOrWhiteSpace(config["PublicUrl"]) && !string.IsNullOrWhiteSpace(config["Smtp:From"]) &&
        (!string.IsNullOrWhiteSpace(config["Mail:ApiKey"]) || !string.IsNullOrWhiteSpace(config["Smtp:Host"]));
    static bool ValidAvatar(string value)
    {
        if (string.IsNullOrEmpty(value))
            return true;
        if (value.Length > 500000)
            return false;
        var parts = value.Split(',', 2);
        if (parts.Length != 2)
            return false;
        byte[] image;
        try
        {
            image = Convert.FromBase64String(parts[1]);
        }
        catch (FormatException) { return false; }
        return image.Length >= 16 && parts[0] switch
        {
            "data:image/png;base64" => image.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            "data:image/jpeg;base64" => image[0] == 255 && image[1] == 216 && image[2] == 255,
            "data:image/webp;base64" => image.AsSpan(0, 4).SequenceEqual("RIFF"u8) && image.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
    static void Ensure(IdentityResult result)
    {
        Check(result.Succeeded, string.Join(" ", result.Errors.Select(x => x.Description)));
    }
    public static async Task<IResult> Send(Member? member, bool reset, UserManager<Member> users, IConfiguration config, IWebHostEnvironment env)
    {
        Check(MailReady(config, env), "Email delivery is unavailable. Contact the administrator.");
        Check(reset, "Only password recovery is supported.");
        var message = "If an account exists, a reset link is on its way.";
        if (member == null || member.Demo)
            return Results.Ok(new
            {
                message
            });
        var token = await users.GeneratePasswordResetTokenAsync(member);
        var route = "reset" + "?email=" + Uri.EscapeDataString(member.Email!) + "&token=" + Uri.EscapeDataString(token);
        if (env.IsDevelopment() && config.GetValue<bool>("LocalMail"))
            return Results.Ok(new
            {
                message = "Local development mailbox",
                route
            });
        var url = config["PublicUrl"]?.TrimEnd('/') + "/#/" + route;
        var subject = "Reset your PraGa Test password";
        var body = "Open this private link to continue: " + url;
        if (!string.IsNullOrWhiteSpace(config["Mail:ApiKey"]))
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            http.DefaultRequestHeaders.Authorization = new("Bearer", config["Mail:ApiKey"]);
            var sent = await http.PostAsJsonAsync("https://api.resend.com/emails", new
            {
                from = config["Smtp:From"],
                to = new[] { member.Email },
                subject,
                text = body
            });
            Check(sent.IsSuccessStatusCode, "Email delivery failed. Retry later or contact support.");
            return Results.Ok(new
            {
                message
            });
        }
        Check(!string.IsNullOrWhiteSpace(config["Smtp:Host"]), "Email delivery is not configured. Contact the administrator.");
        using var smtp = new SmtpClient(config["Smtp:Host"], config.GetValue("Smtp:Port", 587))
        {
            Credentials = new NetworkCredential(config["Smtp:User"], config["Smtp:Password"]),
            EnableSsl = true
        };
        await smtp.SendMailAsync(config["Smtp:From"]!, member.Email!, "Reset your PraGa Test password", "Open this private link to continue: " + url);
        return Results.Ok(new
        {
            message
        });
    }
    public static void AuthenticationRoutes(this RouteGroupBuilder a)
    {
        a.MapGet("/status", (ClaimsPrincipal user, IConfiguration c, IWebHostEnvironment e) => new { mail = MailReady(c, e), signedIn = user.Identity?.IsAuthenticated == true, admin = user.IsInRole("Admin"), demo = c.IsDemo(e) });
        a.MapPost("/demo/{index:int}", async (int index, Db db, UserManager<Member> um, SignInManager<Member> sm, IConfiguration c, IWebHostEnvironment e, HttpContext ctx) =>
        {
            if (!c.IsDemo(e) || index < 0 || index >= Seed.People.Length)
                return Results.NotFound();
            var member = await Seed.Sample(db, um, index);
            await Sessions.Open(member, true, sm, db, ctx);
            return Results.Ok();
        });
        a.MapPost("/{action}", async (string action, Credentials input, UserManager<Member> users, SignInManager<Member> sign, IConfiguration cfg, IWebHostEnvironment env, Db db, HttpContext ctx, Presence presence) =>
        {
            if (action == "logout")
            {
                if (ctx.User.Identity?.IsAuthenticated == true)
                    await Sessions.Close(db, ctx.User.Uid(), Sessions.Ref(ctx.User), presence);
                await sign.SignOutAsync();
                return Results.Ok();
            }
            var email = input.Email?.Trim() ?? "";
            Check(email.Length is >0 and <=200 && (action=="login" || MailAddress.TryCreate(email, out var address) && address.Address == email && email.Contains('@')), "Enter a valid email address.");
            Check(input.Password is { Length: <= 200 }, "Password too long.");
            var m = await users.FindByEmailAsync(email) ?? await users.FindByNameAsync(email);
            if (action == "register")
            {
                Check(m == null, "That email is registered. Sign in or reset your password.");
                Check(input.Accept && input.FullName?.Trim().Length is >= 2 and <= 90 && input.Confirm == input.Password, "Enter your full name, confirm the password and accept the terms.");
                m = new Member { Email = email, UserName = email, FullName = input.FullName!.Trim(), AcceptedAt = DateTime.UtcNow };
                Ensure(await users.CreateAsync(m, input.Password));
                return Results.Ok(new
                {
                    approval = m.Approval
                });
            }
            if (action == "forgot")
                return await Send(m, action == "forgot", users, cfg, env);
            Check(m != null && !m.Suspended && m.Approval != "Rejected" && !m.Demo, "Invalid credentials or link.");
            switch (action)
            {
                case "reset":
                    Ensure(await users.ResetPasswordAsync(m!, input.Token, input.Password));
                    await db.Files.Where(x => x.MemberId == m!.Id && x.Kind == "Recovery").ExecuteDeleteAsync();
                    await Sessions.Close(db, m!.Id, null, presence);
                    break;
                case "login":
                    var result = await sign.CheckPasswordSignInAsync(m!, input.Password, true);
                    if (result.Succeeded)
                        await Sessions.Open(m!, input.Remember, sign, db, ctx);
                    else
                    {
                        db.Add(new Visit { MemberId = m!.Id, Event = "Failed login", Address = Sessions.Mask(ctx) });
                        await db.SaveChangesAsync();
                    }
                    Check(result.Succeeded, result.IsLockedOut ? "Account locked temporarily." : "Invalid email or password.");
                    break;
                default:
                    return Results.NotFound();
            }
            return Results.Ok();
        });
    }
    public static void ProfileRoutes(this RouteGroupBuilder api)
    {
        api.MapPost("/profile", async (Setup dto, Db db, ClaimsPrincipal u, Mentor ai) =>
        {
            var id = u.Uid();
            var p = dto.Profile;
            var g = dto.Goal;
            Check(p.Name.Trim().Length is > 0 and <= 90 && p.Alias.Length <= 50 && p.Age is null or >= 1 and <= 120 && p.Years >= 0 && p.Years <= 85 && p.Relevant >= 0 && p.Relevant <= p.Years, "Check name, age and experience.");
            Check(!p.Public || p.Alias.Trim().Length >= 2, "Choose a public display name.");
            Check(g.Days is >= 1 and <= 730 && g.Minutes is >= 5 and <= 720 && g.Location.Trim().Length is > 0 and <= 150, "Check your target location, duration and minutes.");
            Check(ValidAvatar(p.Picture), "Use a small PNG, JPEG or WebP image.");
            Check(p.Json().Length - p.Picture.Length < 18000, "Profile text is too long.");
            var cat = await db.Catalog.AsNoTracking().Where(e => e.Enabled).ToDictionaryAsync(e => e.Id);
            bool Is(int key, string kind) => cat.GetValueOrDefault(key)?.Kind == kind;
            Check(!string.IsNullOrWhiteSpace(p.Country) && !string.IsNullOrWhiteSpace(p.Location) && !string.IsNullOrWhiteSpace(p.Language), "Complete your personal information.");
            Check(Is(p.IndustryId, "Industry") && Is(p.ProfessionId, "Profession") && Is(p.CurrentRoleId, "Role") && Is(g.RoleId, "Role") && Is(g.LevelId, "Level"), "Select your industry, profession, roles and level.");
            Check(cat[p.ProfessionId].ParentId == p.IndustryId && cat[p.CurrentRoleId].ParentId == p.ProfessionId, "The current role must match the profession and industry.");
            Check(dto.Skills.Length <= 100 && dto.Skills.All(s => Is(s.SkillId, "Skill") && s.Level is >= 1 and <= 4) && dto.Skills.DistinctBy(s => s.SkillId).Count() == dto.Skills.Length, "Invalid skill selection.");
            await using var tx = await db.Database.BeginTransactionAsync();
            var prior = await db.Profiles.SingleOrDefaultAsync(x => x.MemberId == id);
            p.MemberId = id;
            p.Id = prior?.Id ?? 0;
            p.Created = prior?.Created ?? DateTime.UtcNow;
            if (prior != null)
                db.Entry(prior).CurrentValues.SetValues(p);
            else
                db.Add(p);
            await db.Claims.Where(x => x.MemberId == id).ExecuteDeleteAsync();
            db.Claims.AddRange(dto.Skills.Select(s => new ClaimSkill { MemberId = id, SkillId = s.SkillId, Level = s.Level }));
            var old = await db.Goals.SingleOrDefaultAsync(x => x.MemberId == id && x.Active);
            var change = old == null || old.RoleId != g.RoleId || old.LevelId != g.LevelId || old.Location != g.Location;
            if (change)
            {
                if (old != null)
                {
                    old.Active = false;
                    await db.SaveChangesAsync();
                }
                g.MemberId = id;
                g.Id = 0;
                g.Active = true;
                g.Created = DateTime.UtcNow;
                db.Add(g);
            }
            else
            {
                old!.Days = g.Days;
                if (old.Minutes != g.Minutes)
                {
                    var tasks = await db.Roadmap.Where(a => a.GoalId == old.Id).OrderBy(a => a.Id).ToListAsync();
                    foreach (var day in tasks.GroupBy(a => (a.Cycle, a.Day)))
                    {
                        var minutes = Math.Max(0, g.Minutes - day.Where(a => a.Done != null).Sum(a => a.Minutes));
                        var open = day.Where(a => a.Done == null).ToArray();
                        for (int i = 0; i < open.Length; i++)
                            open[i].Minutes = Math.Max(1, minutes / open.Length + (i < minutes % open.Length ? 1 : 0));
                    }
                }
                old.Minutes = g.Minutes;
                g = old;
            }
            await db.SaveChangesAsync();
            await db.Users.Where(x => x.Id == id).ExecuteUpdateAsync(b => b.SetProperty(x => x.Draft, (string?)null).SetProperty(x => x.FullName, p.Name));
            await tx.CommitAsync();
            // Research runs independently after the profile transaction.
            return Results.Ok(new
            {
                change
            });
        });
        api.MapPost("/account", async (Credentials data, UserManager<Member> users, SignInManager<Member> sign, ClaimsPrincipal user, Db db, HttpContext ctx, Presence presence) =>
        {
            var m = (await users.FindByIdAsync(user.Uid()))!;
            if (data.Email == "delete")
            {
                Check(m.Demo || await users.CheckPasswordAsync(m, data.Password), "Check your current password.");
                Check(!user.IsInRole("Admin"), "Transfer administration before deleting this account.");
                await using var tx = await db.Database.BeginTransactionAsync();
                await db.Sessions.Where(x => x.MemberId == m.Id).ExecuteDeleteAsync();
                await db.Reports.Where(x => db.Questions.Any(q => q.Id == x.ItemId && q.OwnerId == m.Id)).ExecuteDeleteAsync();
                await db.Questions.Where(x => x.OwnerId == m.Id).ExecuteDeleteAsync();
                Ensure(await users.DeleteAsync(m));
                await tx.CommitAsync();
                await sign.SignOutAsync();
            }
            else
            {
                Check(data.Password is { Length: <= 200 } && data.Token is { Length: <= 200 }, "Check password length.");
                Ensure(await users.ChangePasswordAsync(m, data.Password, data.Token));
                await db.Files.Where(x => x.MemberId == m.Id && x.Kind == "Recovery").ExecuteDeleteAsync();
                await Sessions.Close(db, m.Id, null, presence);
                await Sessions.Open(m, false, sign, db, ctx);
            }
            return Results.Ok();
        });
        api.MapPost("/resume", async (HttpRequest request, Mentor mentor) =>
        {
            var form = await request.ReadFormAsync();
            var file = form.Files.FirstOrDefault();
            var document = form["document"] == "true";
            Check(file is { Length: > 0 and <= 5000000 }, "Select a PDF or DOCX up to 5 MB.");
            var sections=new List<object>();var text=new StringBuilder();var began=System.Diagnostics.Stopwatch.StartNew();
            void Add(string source,string body,string? review=null){
                Check(began.Elapsed.TotalSeconds<20,"Document processing timed out. Split your document.");
                Check(body.Length+text.Length<=50000,"Over 50,000 characters. Split the document. No fields were applied.");
                text.AppendLine(body);sections.Add(new{source,text=body,review});
            }
            try{
                using var stream=file!.OpenReadStream();byte[] magic=new byte[5];stream.ReadExactly(magic);stream.Position=0;
                var signature=Encoding.ASCII.GetString(magic);
                if(document&&file.FileName.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)){
                   using var reader=new StreamReader(stream);Add("Text file",await reader.ReadToEndAsync(request.HttpContext.RequestAborted));
                }else if(file.FileName.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)&&signature=="%PDF-"){
                  using var pdf=PdfDocument.Open(stream);
                  Check(pdf.NumberOfPages<=60,"Maximum 60 PDF pages.");
                  foreach(var page in pdf.GetPages()){
                   var value=page.Text;Add("Page "+page.Number,value,value.Trim().Length<18?"Partial · use local OCR in Import CV.":null);
                  }
                }else{
                  Check(file.FileName.EndsWith(".docx",StringComparison.OrdinalIgnoreCase)&&signature.StartsWith("PK\u0003\u0004"),"Check file type and contents.");
                  using var zip=new ZipArchive(stream);
                  Check(zip.Entries.Count<=500&&zip.Entries.Sum(x=>x.Length)<=16000000&&zip.GetEntry("word/document.xml")!=null&&!zip.Entries.Any(x=>x.FullName.EndsWith(".bin")),"Unsupported or oversized DOCX archive.");
                  foreach(var part in zip.Entries.Where(x=>Regex.IsMatch(x.FullName,@"^word/(document|header\d*|footer\d*|endnotes|footnotes)\.xml$|^word/_rels/.*\.rels$")).OrderBy(x=>x.Name.StartsWith("header")?0:x.Name=="document.xml"?1:2)){
                    using var xml=XmlReader.Create(part.Open(),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000});
                    var dom=XDocument.Load(xml);
                    if(part.Name.EndsWith(".rels")){
                      foreach(var link in dom.Descendants().Select(x=>x.Attribute("Target")?.Value).Where(x=>x!=null&&x.StartsWith("https://")).Distinct())Add("Link",link!);
                      continue;
                    }
                    var lines=dom.Descendants().Where(x=>x.Name.LocalName=="p").Select(p=>string.Concat(p.Descendants().Where(x=>x.Name.LocalName=="t"&&x.Ancestors().FirstOrDefault(a=>a.Name.LocalName=="p")==p).Select(x=>x.Value)));
                    string body=string.Join("\n",lines);
                    Add(part.Name,body,dom.Descendants().Any(x=>x.Name.LocalName=="drawing")?"Review embedded images separately.":null);
                  }
                }
            }catch(InvalidInput){throw;}catch{throw new InvalidInput("Unreadable or encrypted file. Check the format, remove password protection from an authorized copy, then retry.");}
            var content=text.ToString();Check(content.Trim().Length>=1||sections.Count>0,"No readable sections.");
            if(document)return Results.Ok(new{text=content,sections});
            return Results.Ok(await mentor.ParseResume(content,form["consent"]=="true"));
        }).RequireRateLimiting("generate");
    }
}
