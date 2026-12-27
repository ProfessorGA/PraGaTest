using Forge;
using Xunit;
public class ScoringTests{
 [Fact] public void Weighting(){Assert.Equal(72,Scoring.Weighted([80,68,70,70,66,74],new Rules().Weights));}
 [Theory]
 [InlineData("a|b","b|a",100)]
 [InlineData("a","a|b",0)]
 [InlineData("a|a","a",0)]
 [InlineData("True","False",0)]
 public void ExactSelection(string value,string key,int expected)=>Assert.Equal(expected,Scoring.GradeChoice(value,key));
 [Fact] public void StreakIgnoresDuplicates(){
  var day=DateTime.UtcNow.Date;
  Assert.Equal(2,Scoring.Streak([day,day,day.AddDays(-1),day.AddDays(-3)]));
  Assert.Equal(0,Scoring.Streak([day.AddDays(-2)]));
 }
 [Fact] public void DefaultsSumTo100(){
  Assert.Equal(100,new Rules().Weights.Sum());Assert.Equal(100,new Rules().Rubric.Sum());
 }
 [Fact] public void DuplicateDetection(){Assert.True(Study.Similar("How do you test a query","How DO you test a query"));Assert.False(Study.Similar("Which query","What is access"));}
 [Fact] public void KeywordFallback(){Assert.Equal(50,Scoring.Rubric("Cheque and ledger","ledger|interest|credit|cheque"));}
}

