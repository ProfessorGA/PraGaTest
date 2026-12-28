using Forge;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ProviderTests {
    sealed class Handler : HttpMessageHandler, IHttpClientFactory {
        public readonly Queue<object> Replies = new();
        public readonly List<string> Bodies = new();
        public HttpClient CreateClient(string name) => new(this,false);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
            Bodies.Add(req.Content==null?"":await req.Content.ReadAsStringAsync(cancel));
            return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(Replies.Dequeue())};
        }
        public void Reply(object value)=>Replies.Enqueue(new{choices=new[]{new{message=new{content=value.Json()}}},usage=new{total_tokens=250}});
    }
    readonly Handler fake=new();
    readonly Db db=new(new DbContextOptionsBuilder<Db>().ConfigureWarnings(o=>o.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)).UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    Mentor Service(bool ai=true,bool judge=false)=>new(db,fake,new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string>{
        ["AI:Key"]=ai?"test":"",["AI:CostPerMillion"]="2",["Jobs:Id"]="sample",["Jobs:Key"]="sample",["Judge:Languages:Python"]="71",["Judge:Url"]=judge?"https://test.invalid":""
    }).Build(),NullLogger<Mentor>.Instance);
    [Fact] public async Task ResumeRemainsLocalWithoutConsent(){
        var parsed=await Service().ParseResume("Three projects and 7 years of experience",false);
        Assert.Contains("Local keyword scan",parsed.Json());Assert.Empty(fake.Bodies);
    }
    [Fact] public async Task MarketRequiresConsentAndLinksEvidence(){
        var role=new Entry{Id=1,Kind="Role",Name="QA Lead"};
        var level=new Entry{Id=2,Kind="Level",Name="Senior"};
        var skill=new Entry{Id=3,Kind="Skill",Name="Automation"};
        db.AddRange(role,level,skill);await db.SaveChangesAsync();
        var goal=new Goal{Id=1,RoleId=1,LevelId=2,Location="Example"};
        var mentor=Service(false);
        await mentor.ResearchGoal(goal,new Bio{Consent=false});Assert.Empty(fake.Bodies);
        fake.Replies.Enqueue(new{results=new[]{new{title="QA Lead",description="Automation team",redirect_url="https://example.test/job",created="2025-10-10"}}});
        await mentor.ResearchGoal(goal,new Bio{Consent=true}); Assert.Single(db.MarketHistory);Assert.Equal(3,db.Requirements.Single().SkillId); Assert.Contains("example.test/job",db.MarketHistory.Single().References);
        Assert.True(mentor.Jobs);Assert.False(mentor.Available);
    }
    [Fact] public async Task SandboxIsFailClosedAndSendsLimits(){
        var task=new Item{Tests="""[["1","2"],["3","4"]]"""};
        Assert.Null(await Service().RunCode(task,"example"));
        Assert.Empty(fake.Bodies);
        fake.Replies.Enqueue(new[]{new{id=71,name="Python (3.12)"}});fake.Replies.Enqueue(new{status=new{id=3}});fake.Replies.Enqueue(new{status=new{id=4}});
        var decision=await Service(judge:true).RunCode(task,"example","Python","Python (3.12)");
        Assert.Equal(50,decision.Scores[0]);Assert.All(fake.Bodies.Skip(1),b=>{Assert.Contains("language_id\":71",b);Assert.Contains("cpu_time_limit",b);Assert.Contains("memory_limit",b);Assert.Contains("\"enable_network\":false",b);});
    }
    [Fact] public async Task TutorValidatesRetriesAndCaches(){
        db.Add(new Entry{Kind="Role",Name="Lead",Id=1});await db.SaveChangesAsync();
        fake.Reply(new{malformed=true});
        fake.Reply(new Lesson("Description",["one"],"A worked example","pitfall","task","interview","reply"));
        var mentor=Service();var goal=new Goal{RoleId=1};var skill=new Entry{Id=2,Name="Test design"};
        for(int n=0;n<2;n++){
            var response=await mentor.Teach(skill,goal,new Bio{Consent=true},"");
            Assert.Contains("A worked example",response.Json());
        }
        Assert.Equal(2,fake.Bodies.Count);Assert.Single(db.Usage.Where(x=>x.Success));Assert.Equal(.0005,db.Usage.Single(x=>x.Success).Cost,6);
    }
    [Fact] public async Task UnverifiedAnswersAreExcluded(){
        var skill=new Entry{Id=4,Kind="Skill",Name="SQL Server"};
        fake.Reply(new{questions=new[]{new Generated(4,"Which plan shows runtime statistics?","Single choice",["Actual","Estimated"],"Actual","Actual plans include runtime statistics.","","Advanced")}});
        fake.Reply(new{correct=new[]{false}});
        Assert.Empty(await Service().Generate(new{},["Single choice"],[skill],1,"Advanced"));
        Assert.Equal(2,fake.Bodies.Count);
    }
}

