using Wun.Core;
namespace Jellyfin.Plugin.Wun;
public sealed record ReleaseEvent(DateOnly Date,string Type,string? Country,int? Season=null,int? Episode=null);
public sealed record ReleaseView(string State,ReleaseEvent? Next,string Source,ReleaseEvent[] Events){public string? ProductionStatus{get;init;}}
public static class ReleaseProjection
{
 public static ReleaseView Select(IEnumerable<ReleaseEvent> events,string country,DateOnly today){
  var rows=events.Distinct().OrderBy(x=>x.Date).ThenBy(x=>x.Type).ToArray();
  var regional=rows.Where(x=>x.Country==country&&x.Type!="Premiere").ToArray();
  var candidates=regional.Length>0?regional:rows.Where(x=>x.Type!="Premiere").ToArray();
  var next=candidates.FirstOrDefault(x=>x.Date>today);
  return new(next!=null?"Upcoming":candidates.Length>0?"Released":"Undated",next??candidates.LastOrDefault(),"TMDb",rows);
 }
 public static string Normalize(string? status)=>new string((status??"").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
 public static ReleaseView Resolve(ReleaseView view,string? status,bool series,DateOnly today){
  var normalized=Normalize(status);var started=view.Events.Any(x=>x.Type=="Episode"&&x.Date<=today);
  var state=normalized switch{
   "canceled" or "cancelled"=>"ProductionCanceled",
   "ended" when series=>"Ended",
   _ when view.State=="Upcoming"=>series?(started?"Airing":"Upcoming"):view.Next?.Type=="Digital"&&(normalized=="released"||view.Events.Any(x=>x.Type=="Cinema"&&x.Date<=today))?"DigitalUpcoming":"Upcoming",
   _ when series&&started&&normalized is "returningseries" or "inproduction"=>"AwaitingEpisodes",
   "inproduction"=>"InProduction",
   "postproduction"=>"PostProduction",
   "planned" or "pilot"=>"Planned",
   "released"=>"Released",
   _=>"Undated"
  };
  return view with{State=state,ProductionStatus=status,Next=state is "ProductionCanceled" or "Ended"?null:view.Next};
 }
 public static ReleaseView Series(IEnumerable<ReleaseEvent> events,string? status,DateOnly today)=>Resolve(Select(events,"",today),status,true,today);
 public static ReleaseView Summary(object? series,DateOnly today){
  if(series==null)return new("Unavailable",null,"TMDb",[]);
  var events=new List<ReleaseEvent>();
  foreach(var name in new[]{"LastEpisodeToAir","NextEpisodeToAir"}){
   var ep=NativeSchedule.Prop(series,name);if(NativeSchedule.Date(ep,"AirDate") is {} date)events.Add(new(DateOnly.FromDateTime(date),"Episode",null,NativeSchedule.Num(ep,"SeasonNumber"),NativeSchedule.Num(ep,"EpisodeNumber")));
  }
  if(NativeSchedule.Date(series,"FirstAirDate") is {} first)events.Add(new(DateOnly.FromDateTime(first),"Episode",null,1,1));
  return Series(events,NativeSchedule.Prop(series,"Status")?.ToString(),today);
 }
 public static async Task<ReleaseView> LoadSummary(NativeSchedule schedule,string kind,string id,CancellationToken ct){
  try{var remote=await schedule.Get(int.Parse(id),null,ct,kind);return remote==null?new("Unavailable",null,"TMDb",[]):kind=="Movie"?Movie(remote,schedule.Country):Summary(remote,DateOnly.FromDateTime(DateTime.UtcNow));}
  catch(OperationCanceledException){throw;}catch{return new("Unavailable",null,"TMDb",[]);}
 }
 public static ReleaseView Movie(object? movie,string configCountry){
  if(movie==null)return new("Unavailable",null,"TMDb",[]);
  var events=new List<ReleaseEvent>();
  foreach(var region in NativeSchedule.Rows(NativeSchedule.Prop(movie,"ReleaseDates"),"Results"))
   foreach(var row in NativeSchedule.Rows(region,"ReleaseDates")){
    var date=NativeSchedule.Date(row,"ReleaseDate");if(!date.HasValue)continue;
    var type=NativeSchedule.Num(row,"Type");var name=type switch{1=>"Premiere",2 or 3=>"Cinema",4=>"Digital",5=>"Physical",6=>"TV",_=>"Unknown"};
    events.Add(new(DateOnly.FromDateTime(date.Value),name,NativeSchedule.Prop(region,"Iso_3166_1") as string));
   }
  if(events.Count==0&&NativeSchedule.Date(movie,"ReleaseDate") is {} fallback)events.Add(new(DateOnly.FromDateTime(fallback),"International",null));
  return Resolve(Select(events,configCountry,DateOnly.FromDateTime(DateTime.UtcNow)),NativeSchedule.Prop(movie,"Status")?.ToString(),false,DateOnly.FromDateTime(DateTime.UtcNow));
 }
 public static async Task<ReleaseView> Load(NativeSchedule schedule,Selection selection,CancellationToken ct){
  try{
   var remote=await schedule.Get(int.Parse(selection.TmdbId),null,ct,selection.Kind.ToString());
   if(remote==null)return new("Unavailable",null,"TMDb",[]);
   if(selection.Kind==MediaKind.Movie)return Movie(remote,schedule.Country);
   if(!selection.Season.HasValue)return Summary(remote,DateOnly.FromDateTime(DateTime.UtcNow));
   var events=new List<ReleaseEvent>();
   foreach(var season in NativeSchedule.Rows(remote,"Seasons").Where(x=>selection.Season.HasValue?NativeSchedule.Num(x,"SeasonNumber")==selection.Season:NativeSchedule.Num(x,"SeasonNumber")>0).Take(40)){
    int sn=NativeSchedule.Num(season,"SeasonNumber");var detail=await schedule.Get(int.Parse(selection.TmdbId),sn,ct);
    if(detail==null)return new("Unavailable",null,"TMDb",[]);
    foreach(var ep in NativeSchedule.Rows(detail,"Episodes")){
     int en=NativeSchedule.Num(ep,"EpisodeNumber");if(selection.Episode.HasValue&&selection.Episode!=en)continue;
     if(NativeSchedule.Date(ep,"AirDate") is {} date)events.Add(new(DateOnly.FromDateTime(date),"Episode",null,sn,en));
    }
   }
   return Series(events,NativeSchedule.Prop(remote,"Status")?.ToString(),DateOnly.FromDateTime(DateTime.UtcNow));
  }catch(OperationCanceledException){throw;}catch{return new("Unavailable",null,"TMDb",[]);}
 }
}
