using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Wun.Core;
using Xunit;

public sealed partial class AccessTests
{
 [Fact] public async Task SeasonOnlyRequestsAreVisibleWithoutBecomingAWholeSeriesRequest()
 {
  using var first=Client(user);using var second=Client(other);
  foreach(var season in new[]{1,2})
   (await first.PostAsJsonAsync("/WUN/v1/requests",new{Kind="Series",TmdbId="42",Season=season})).EnsureSuccessStatusCode();
  var search=await second.GetFromJsonAsync<JsonElement>("/WUN/v1/search?query=Loki&kind=Series");
  var card=search[0];Assert.False(card.TryGetProperty("requestId",out var id)&&id.ValueKind!=JsonValueKind.Null);
  var scopes=card.GetProperty("requests");Assert.Equal(2,scopes.GetArrayLength());
  Assert.Equal(new[]{1,2},scopes.EnumerateArray().Select(s=>s.GetProperty("season").GetInt32()));
  Assert.All(scopes.EnumerateArray(),s=>{Assert.Equal(1,s.GetProperty("supportCount").GetInt32());Assert.False(s.GetProperty("supporting").GetBoolean());});
  var repeated=await second.PostAsJsonAsync("/WUN/v1/requests",new{Kind="Series",TmdbId="42",Season=1});repeated.EnsureSuccessStatusCode();
  var body=await repeated.Content.ReadFromJsonAsync<JsonElement>();Assert.True(body.GetProperty("existingRequest").GetBoolean());
  Assert.Equal(2,store.ForTitle(MediaKind.Series,"42").Length);
  var refreshed=await second.GetFromJsonAsync<JsonElement>("/WUN/v1/request-scopes?kind=Series&tmdbId=42");
  Assert.Equal(2,refreshed[0].GetProperty("supportCount").GetInt32());Assert.True(refreshed[0].GetProperty("supporting").GetBoolean());
  Assert.Equal(1,refreshed[1].GetProperty("supportCount").GetInt32());Assert.False(refreshed[1].GetProperty("supporting").GetBoolean());
 }
 [Fact] public async Task WholeSeriesAndEpisodesKeepTheirOwnParticipation()
 {
  var whole=store.Create(user,new(MediaKind.Series,"42","Series"),[]);
  store.Create(user,new(MediaKind.Series,"42","Series",1,2),[]);
  store.Create(user,new(MediaKind.Movie,"42","Movie"),[]);
  using var c=Client(other);
  (await c.PutAsJsonAsync($"/WUN/v1/requests/{whole.Id}/support?enabled=true",new{})).EnsureSuccessStatusCode();
  var scopes=await c.GetFromJsonAsync<JsonElement>("/WUN/v1/request-scopes?kind=Series&tmdbId=42");
  Assert.Equal(2,scopes.GetArrayLength());Assert.True(scopes[0].GetProperty("supporting").GetBoolean());Assert.False(scopes[1].GetProperty("supporting").GetBoolean());
 }
 [Fact] public async Task ScopeLookupRespectsAuthenticationMetadataVisibilityAndPrivateFields()
 {
  store.Create(user,new(MediaKind.Series,"42","Private title",1),[]);
  using var anon=Client();Assert.Equal(HttpStatusCode.Unauthorized,(await anon.GetAsync("/WUN/v1/request-scopes?kind=Series&tmdbId=42")).StatusCode);
  using var c=Client(other);var reply=await c.GetAsync("/WUN/v1/request-scopes?kind=Series&tmdbId=42");reply.EnsureSuccessStatusCode();
  var text=await reply.Content.ReadAsStringAsync();Assert.DoesNotContain(user.ToString(),text);Assert.DoesNotContain("Private title",text);Assert.DoesNotContain("requester",text);Assert.True(reply.Headers.CacheControl!.NoStore);
  access.Denied=other;Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync("/WUN/v1/request-scopes?kind=Series&tmdbId=42")).StatusCode);
 }
 [Theory][InlineData("kind=Invalid&tmdbId=42")][InlineData("kind=Series&tmdbId=0")][InlineData("kind=Series&tmdbId=0042")]
 public async Task ScopeLookupRejectsInvalidIdentifiers(string query)
 {using var c=Client(user);Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync("/WUN/v1/request-scopes?"+query)).StatusCode);}
}
