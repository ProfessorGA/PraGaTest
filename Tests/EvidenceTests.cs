using Xunit;
using Forge;
public class EvidenceTests{
 static readonly DateTime Now=new(2026,12,28,10,0,0,DateTimeKind.Utc);
 static Observation Row(int n,int score=100,int days=0)=>new(1,n,Now.AddDays(-days),"case"+n,n%2==0?"Applied":"Knowledge",score,n%2==0,n%2==0);
 static Proficiency Measure(params Observation[] rows)=>Measurement.Evaluate(rows,new(),"Asia/Kolkata",Now);
 [Fact] public void LegitimatePerfectIsNotMastery(){
   Assert.Equal("Not assessed",Measure().Status);Assert.Null(Measure().Estimate);
   var x=Measure(Row(1));Assert.Equal(100,x.Estimate);Assert.Equal("Provisional",x.Status);Assert.False(x.Sufficient);
   Assert.Equal("Validation pending",Measure(Enumerable.Range(1,5).Select(x=>Row(x)).ToArray()).Status);
   Assert.Equal("Stale",Measure(Row(1,100,91)).Status);
 }
 [Fact] public void IndependentAndDelayed(){
   Assert.Equal(0,Measure(Row(1,0,1),Row(1)).Estimate);
   var all=Enumerable.Range(1,10).Select(x=>Row(x,100,x%3)).Append(Row(1,80,15)).ToArray();
   var result=Measure(all);Assert.True(result.Retained);Assert.Equal(10,result.Tasks);Assert.Equal(100,result.Estimate);Assert.Equal("Expert",result.Status);
   Assert.Equal("Validation pending",Measurement.Evaluate(all,new Rules{ExpertTasks=11},"UTC",Now).Status);
   Assert.NotEqual("Expert",Measure(all.Append(Row(2,0,4) with{Family="contradiction"}).Append(Row(4,0,5) with{Family="second"}).ToArray()).Status);
 }
 [Fact] public void AllTimeCountsAndTies(){
   var attempts=new[]{new Attempt{Correct=1,Evaluated=1},new Attempt{Correct=4,Evaluated=9,Skipped=2,Pending=3}};
   Assert.Equal(50,Measurement.Accuracy(attempts).Percent);
   var large=Enumerable.Repeat(attempts,140).SelectMany(x=>x);
   Assert.Equal(1400,Measurement.Accuracy(large).Denominator);Assert.Equal(50,Measurement.Accuracy(large).Percent);
   Assert.Null(Measurement.Accuracy([]).Percent);
   var ranks=Routes.Competition([120,90,120]);Assert.Equal(1,ranks[120]);Assert.Equal(3,ranks[90]);
 }
 [Fact] public void ResetWindowAndLocalDay(){
  Assert.False(Support.Valid(new StudyFile{Key="operator",Updated=Now.AddMinutes(-15)},Now));
  Assert.True(Support.Valid(new StudyFile{Key="operator",Updated=Now.AddMinutes(-14)},Now));
  Assert.Equal(29,Platform.Date(Now.AddHours(8.5),"Asia/Kolkata").Day);
  Assert.Equal("in",Daily.Region("Bengaluru","India","us"));
  Assert.False(CatalogV4.Mentions("JavaScript","Java"));Assert.False(CatalogV4.Mentions("React Native","React"));
  Assert.True(CatalogV4.Mentions("C sharp, Selenium","C#"));
 }
}
