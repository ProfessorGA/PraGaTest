using System.Text.Json;
using System.Text.RegularExpressions;
using static Forge.Access;
namespace Forge;
public record RuntimeOption(string Language,string Template,string Status,int Id=0,string Version="");
public record Execution(string Status,string Output,string Error,string Time,string Memory,bool Passed);
public sealed class Runner(IConfiguration config,IHttpClientFactory factory){
 public static readonly Dictionary<string,string> Templates=new(){
  ["C#"]="using System;\nclass Program { static void Main() { var input=Console.ReadLine(); } }",
  ["Python"]="line = input()\n",
  ["JavaScript"]="const line = require('fs').readFileSync(0,'utf8').trim();",
  ["TypeScript"]="declare function require(s:string):any;\nconst line:string = require('fs').readFileSync(0,'utf8').trim();",
  ["Java"]="class Main { public static void main(String[] args) { String input = new java.util.Scanner(System.in).nextLine(); } }",
  ["SQL"]="-- SQLite · orders(customer TEXT, amount INTEGER), payments(customer TEXT, amount INTEGER)\n",
  ["C++"]="#include <iostream>\n#include <string>\nint main(){ std::string line; std::getline(std::cin,line); }",
  ["C"]="#include <stdio.h>\nint main(void){ char line[4096]; fgets(line,sizeof line,stdin); return 0; }",
  ["Go"]="package main\nimport (\"bufio\";\"os\")\nfunc main(){ s:=bufio.NewScanner(os.Stdin);s.Scan(); _=s.Text() }",
  ["Rust"]="fn main(){let mut line=String::new();std::io::stdin().read_line(&mut line).unwrap();}",
  ["Kotlin"]="fun main(){ val line = readLine() }",
  ["Swift"]="let line = readLine() ?? \"\"",
  ["PHP"]="<?php\n$line=trim(fgets(STDIN));",
  ["Ruby"]="line = gets.chomp",
  ["Dart"]="import 'dart:io';\nvoid main(){final line = stdin.readLineSync();}",
  ["R"]="line <- readLines('stdin',n=1)",
  ["Scala"]="object Main extends App { val line = scala.io.StdIn.readLine() }",
  ["Bash"]="#!/bin/bash\nIFS= read -r line",
 };
 string? Url=>config["Judge:Url"]?.TrimEnd('/');
 HttpClient Client(){
  var client=factory.CreateClient("external");client.Timeout=TimeSpan.FromSeconds(12);client.MaxResponseContentBufferSize=128000;
  if(config["Judge:Token"] is string token)client.DefaultRequestHeaders.Add("X-Auth-Token",token);return client;
 }
 public async Task<RuntimeOption[]> Discover(){
   var rows=Templates.Select(t=>new RuntimeOption(t.Key,t.Value,"Editor only · provider not configured")).ToArray();
   if(!Uri.TryCreate(Url,UriKind.Absolute,out var url)||url.Scheme!="https"||url.UserInfo!="")return rows;
   try{
    using var client=Client();
    var entries=await client.GetFromJsonAsync<JsonElement[]>(Url+"/languages");
    return rows.Select(row=>{
      var key=row.Language switch{"C#"=>"CSharp","C++"=>"Cpp",_=>row.Language};
      var id=config.GetValue<int?>("Judge:Languages:"+key)??config.GetValue<int?>("Judge:Languages:"+row.Language);
      if(!(id>0))return row with {Status="Editor only · disabled"};
      var match=entries!.SingleOrDefault(e=>e.GetProperty("id").GetInt32()==id);
      var name=match.ValueKind==JsonValueKind.Object?match.GetProperty("name").GetString()??"":"";
      var prefix=row.Language=="SQL"?"SQL(?:ite)?":Regex.Escape(row.Language);
      if(!Regex.IsMatch(name,"^"+prefix+@"(?:\s|\().*\d",RegexOptions.IgnoreCase)||row.Language=="SQL"&&!name.Contains("sqlite",StringComparison.OrdinalIgnoreCase))
        return row with {Status="Editor only · runtime mismatch"};
      return row with {Id=id.Value,Status="Available",Version=name};
    }).ToArray();
   }catch{return rows.Select(r=>r with{Status="Editor only · discovery unavailable"}).ToArray();}
 }
 public async Task<RuntimeOption> Resolve(string language){
    var row=(await Discover()).SingleOrDefault(x=>x.Language==language);
    Check(row?.Id>0,row?.Status??"Unknown runtime.");return row!;
 }
 public static string Fixture(string input)=>"CREATE TABLE orders(customer TEXT,amount INTEGER); CREATE TABLE payments(customer TEXT,amount INTEGER); "+(input=="alternate"?
 "INSERT INTO orders VALUES ('A',5),('B',8),('B',1); INSERT INTO payments VALUES ('A',5),('B',4),('B',2);":
 "INSERT INTO orders VALUES ('A',4),('A',7),('B',2); INSERT INTO payments VALUES ('A',6),('B',2);")+"\n";
 public static Item Assignment(int skill,string task){
   var item=new Item{SkillId=skill,Format="Coding",Difficulty="Intermediate",Competency="Applied",Family="code/"+task,Source="Reviewed sandbox cases",Rubric="Equal weight per isolated case. Check input boundaries and output formatting.",Answer="Check your output against the published example."};
   (item.Prompt,item.Tests,item.Explanation)=task switch{
    "Database queries"=>("SQLite · return customer and outstanding amount for unpaid balances, sorted by customer. Example orders A 4, A 7, B 2 and payments A 6, B 2 → A|5.", """[["sample","A|5"],["alternate","B|3"]]""","Aggregate each table before joining. Avoid multiplying orders and payments."),
    "API design"=>("Local order fixture · input request ID and integer quantity. Return 400 for nonpositive quantities, otherwise 201. Example B 5 → 201.", """[["A 0","400"],["B 7","201"],["C -8","400"]]""","Test the boundary between zero and one."),
    "Debugging"=>("Print the sum of all space-separated integers. Example 1 2 3 → 6.", """[["5","5"],["1 -2","-1"],["2 2 3","7"]]""","Include the final element, even in a one-element input."),
    "Refactoring"=>("Print each input word once, preserving input order. Example a b a → a b.", """[["z a z b","z a b"],["x","x"],["a a a","a"]]""","Track seen words separately from output order."),
    "Algorithms"=>("Read space-separated integers. Print the first occurring once or -1. Example 2 4 2 9 → 4.", """[["9 5 5 2","9"],["4 4","-1"],["0 -2 0","-2"]]""","Count occurrences, then scan the original order."),
    _=>throw new InvalidInput("Choose a reviewed coding task.")};
   return item;
 }
 public async Task<Execution> Run(RuntimeOption row,string code,string input,string expected){
  Check(row.Id>0&&code.Length is >0 and <16000&&input.Length<=3000&&expected.Length<=3000,"Check runtime and submission size.");
  try{
   using var client=Client();bool sql=row.Language=="SQL";
   using var resp=await client.PostAsJsonAsync(Url+"/submissions?wait=true",new{
    language_id=row.Id,source_code=sql?Fixture(input)+code:code,stdin=sql?"":input,expected_output=expected,
    cpu_time_limit=2,wall_time_limit=5,memory_limit=128000,max_file_size=128,enable_network=false,number_of_runs=1});
   resp.EnsureSuccessStatusCode();var data=await resp.Content.ReadFromJsonAsync<JsonElement>();
   string Value(string field)=>data.TryGetProperty(field,out var f)?new string(f.ToString().Take(6000).ToArray()):"";
   int status=data.GetProperty("status").GetProperty("id").GetInt32();
   Check(status is >=3 and <=12,"Execution service unavailable or still processing. Retry later.");
   return new(status switch{3=>"Passed",4=>"Output mismatch",5=>"Program time limit exceeded",6=>"Compilation failed",_=>"Runtime error"},Value("stdout"),Value("stderr")+Value("compile_output"),Value("time"),Value("memory"),status==3);
  }catch(InvalidInput){throw;}catch(TaskCanceledException){throw new InvalidInput("Runner timed out. No result recorded.");}catch{throw new InvalidInput("Runner unavailable. No result recorded.");}
 }
}
