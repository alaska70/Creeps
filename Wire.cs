global using System;
global using System.Linq;
global using System.Collections.Generic;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using Creeps.Core;
public static unsafe class Wire {
 static World world=new();
 static nint result;
 public static Dictionary<string,object> Map(params object[] pairs){
  var d=new Dictionary<string,object>(pairs.Length/2);
  for(int i=0;i<pairs.Length;i+=2)d[(string)pairs[i]]=pairs[i+1];return d;
 }
 static void Write(StringBuilder b,object? o){
  switch(o){
   case null:b.Append("null");break;
   case string s:b.Append(JsonEncodedText.Encode(s).ToString().Insert(0,"\"")).Append('"');break;
   case bool value:b.Append(value?"true":"false");break;
   case GameMode c:Write(b,Config(c));break;
   case IDictionary d:b.Append('{');bool first=true;foreach(DictionaryEntry e in d){if(!first)b.Append(',');first=false;Write(b,e.Key);b.Append(':');Write(b,e.Value);}b.Append('}');break;
   case IEnumerable seq:b.Append('[');bool f=true;foreach(var v in seq){if(!f)b.Append(',');f=false;Write(b,v);}b.Append(']');break;
   case double n:b.Append(double.IsFinite(n)?n.ToString("R",CultureInfo.InvariantCulture):"null");break;
   default:b.Append(Convert.ToString(o,CultureInfo.InvariantCulture));break;
  }
 }
 static object Config(GameMode c)=> Map("mode",c.Mode,"difficulty",c.Difficulty,"gold",c.Gold,"lives",c.Lives,"growth",c.Growth,"waves",c.Waves,"interval",c.Interval,"interest",c.Interest,"resale",c.Resale,"entrances",c.Entrances,"towers",c.Towers,"creeps",c.Creeps,"bosses",c.Bosses,"earlyBonus",c.EarlyBonus,"unlimited",c.Unlimited,"random",c.Random,"trickle",c.Trickle,"ai",c.Ai,"fixed",c.Fixed,"noSell",c.NoSell,"overlap",c.Overlap,"towerLimit",c.TowerLimit);
 static GameMode Custom(JsonElement e)=>new(){ Gold=e.GetProperty("gold").GetInt32(),
Lives=e.GetProperty("lives").GetInt32(),
Growth=e.GetProperty("growth").GetInt32(),
Waves=e.GetProperty("waves").GetInt32(),
Interval=e.GetProperty("interval").GetInt32(),
Interest=e.GetProperty("interest").GetInt32(),
Resale=e.GetProperty("resale").GetInt32(),
Entrances=e.GetProperty("entrances").GetInt32(),
Towers=e.GetProperty("towers").EnumerateArray().Select(v=>v.GetInt32()).ToArray(),
Creeps=e.GetProperty("creeps").EnumerateArray().Select(v=>v.GetInt32()).ToArray(),
Bosses=e.GetProperty("bosses").GetBoolean(),
EarlyBonus=e.GetProperty("earlyBonus").GetBoolean(),
Unlimited=e.GetProperty("unlimited").GetBoolean(),
Random=e.GetProperty("random").GetBoolean(),
Trickle=e.GetProperty("trickle").GetBoolean(),
Ai=e.GetProperty("ai").GetBoolean(),
Fixed=e.GetProperty("fixed").GetBoolean(),
NoSell=e.GetProperty("noSell").GetBoolean(),
Overlap=e.GetProperty("overlap").GetBoolean(),
TowerLimit=e.GetProperty("towerLimit").GetInt32() };
 [UnmanagedCallersOnly(EntryPoint="CreepsCall")]
 public static nint Call(nint input){
  try{
   using var doc=JsonDocument.Parse(Marshal.PtrToStringUTF8(input)!);var a=doc.RootElement;object response;
   switch(a[0].GetString()){
    case "Presets":response=GameMode.Presets();break;
    case "GetLayout":response=world.Layout();break;
    case "KillHeatMap":response=world.KillHeatMap();break;
    case "CanBuild":response=world.CanBuild(a[1].GetInt32(),a[2].GetInt32());break;
    case "Tick":response=world.Tick(a[1].GetDouble(),a[2].GetInt32(),a[3].GetBoolean());break;
    case "RestartMode":world.RestartMode(GameMode.Create(a[1].GetString()!,a[2].GetString()!,a[3].ValueKind==JsonValueKind.Object?Custom(a[3]):null),a.GetArrayLength()>4?a[4].GetInt32():null);response=world.Layout();break;
    case "Action":int tile=a[2].GetInt32(),stat=a[3].GetInt32();bool ok=a[1].GetString() switch {"priority-monster"=>world.TogglePriorityMonster(tile,stat),"build"=>world.Build(tile,stat),"upgrade"=>world.Upgrade(tile),"sell"=>world.Sell(tile),"target-preference"=>world.SetTargetPreference(tile,stat),"activate-snap"=>world.ActivateSnap(tile),"send-wave"=>world.SendWave(),"send-through"=>world.SendThrough(tile),"auto-play"=>world.SetAutoPlay(stat),_=>false};response=Map("success",ok,"state",world.Snapshot());break;
    default:throw new ArgumentException();
   }
   var b=new StringBuilder();Write(b,response);return Return(b.ToString());
  }catch(Exception ex){var b=new StringBuilder();Write(b,Map("error",ex.Message));return Return(b.ToString());}
 }
 static nint Return(string s){if(result!=0)Marshal.FreeCoTaskMem(result);return result=Marshal.StringToCoTaskMemUTF8(s);}
}
