using Jellyfin.Plugin.Wun;
using Xunit;
public class ReleaseTests {
 [Fact] public void FutureOnlySeriesIsUpcoming(){Assert.Equal("Upcoming",ReleaseProjection.Series([new(new(2099,1,1),"Episode",null,1,1)],"ReturningSeries",new(2026,11,8)).State);}
 [Fact] public void WeeklyAnimeWithPastAndFutureEpisodesIsAiring(){Assert.Equal("Airing",ReleaseProjection.Series([new(new(2026,11,1),"Episode",null,1,1),new(new(2026,11,15),"Episode",null,1,2)],"ReturningSeries",new(2026,11,8)).State);}
 [Fact] public void OngoingWithoutDateAwaitsEpisodes(){Assert.Equal("AwaitingEpisodes",ReleaseProjection.Series([new(new(2026,11,1),"Episode",null,1,1)],"ReturningSeries",new(2026,11,8)).State);}
 [Fact] public void EndedSeriesDoesNotAwaitEpisodes(){Assert.Equal("Released",ReleaseProjection.Series([new(new(2026,11,1),"Episode",null,1,1)],"Ended",new(2026,11,8)).State);}
 static readonly DateOnly Today=new(2026,11,8);
 [Fact] public void RegionalFutureWinsOverEarlierInternational(){var v=ReleaseProjection.Select([new(new(2026,10,1),"Cinema","US"),new(new(2026,11,26),"Cinema","BR")],"BR",Today);Assert.Equal("Upcoming",v.State);Assert.Equal(new DateOnly(2026,11,26),v.Next!.Date);}
 [Fact] public void FutureDigitalFollowsPastCinema(){var v=ReleaseProjection.Select([new(new(2026,10,1),"Cinema","BR"),new(new(2026,12,1),"Digital","BR")],"BR",Today);Assert.Equal("Digital",v.Next!.Type);}
 [Fact] public void PremiereAloneIsNotPublicRelease(){Assert.Equal("Undated",ReleaseProjection.Select([new(new(2026,12,1),"Premiere","BR")],"BR",Today).State);}
 [Fact] public void MissingDatesRemainUnknown(){Assert.Equal("Undated",ReleaseProjection.Select([],"BR",Today).State);}
 [Fact] public void TodayIsReleased(){Assert.Equal("Released",ReleaseProjection.Select([new(Today,"Cinema","BR")],"BR",Today).State);}
 [Fact] public void ProviderShapeExtractsDateAndCountry(){var movie=new {ReleaseDates=new {Results=new[]{new {Iso_3166_1="BR",ReleaseDates=new[]{new {ReleaseDate=new DateTime(2099,11,26),Type=3}}}}}};var v=ReleaseProjection.Movie(movie,"BR");Assert.Equal("Upcoming",v.State);Assert.Equal("BR",v.Next!.Country);Assert.Equal("Cinema",v.Next.Type);}
}

public sealed partial class AccessTests {
 [Fact] public async Task ReleaseSortingPreservesPersonalScopeAndPagination(){
  store.Create(other,new(Wun.Core.MediaKind.Movie,"51","Hidden"),[]);
  store.Create(user,new(Wun.Core.MediaKind.Movie,"52","Mine"),[]);
  using var c=Client(user);
  var page=await System.Net.Http.Json.HttpClientJsonExtensions.GetFromJsonAsync<System.Text.Json.JsonElement>(c,"/WUN/v1/requests?sort=release&limit=1");
  var row=Assert.Single(page.GetProperty("items").EnumerateArray());Assert.Equal("52",row.GetProperty("selection").GetProperty("tmdbId").GetString());Assert.False(page.GetProperty("hasMore").GetBoolean());
  var empty=await System.Net.Http.Json.HttpClientJsonExtensions.GetFromJsonAsync<System.Text.Json.JsonElement>(c,"/WUN/v1/requests?release=upcoming");Assert.Empty(empty.GetProperty("items").EnumerateArray());
 }
}
