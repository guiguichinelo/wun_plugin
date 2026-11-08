using Jellyfin.Plugin.Wun;
using Xunit;
public class ProductionStateTests{
 static readonly DateOnly Today=new(2026,11,8);
 [Theory][InlineData("Canceled","ProductionCanceled")][InlineData("Cancelled","ProductionCanceled")][InlineData("Ended","Ended")]
 public void TerminalStatusWinsOverOldFutureDate(string status,string expected){var v=ReleaseProjection.Series([new(new(2099,1,1),"Episode",null,1,1)],status,Today);Assert.Equal(expected,v.State);Assert.Null(v.Next);Assert.Single(v.Events);}
 [Theory][InlineData("In Production","InProduction")][InlineData("Post Production","PostProduction")][InlineData("Planned","Planned")][InlineData("Rumored","Undated")][InlineData("Unknown","Undated")]
 public void UndatedStatusIsNeverGuessed(string status,string expected){Assert.Equal(expected,ReleaseProjection.Series([],status,Today).State);}
 [Fact]public void OldDateDoesNotProveRelease(){var view=ReleaseProjection.Select([new(new(2001,1,1),"Cinema",null)],"BR",Today);Assert.Equal("InProduction",ReleaseProjection.Resolve(view,"In Production",false,Today).State);}
 [Fact]public void DigitalAfterCinemaIsSeparateStage(){var v=ReleaseProjection.Select([new(new(2026,10,1),"Cinema","US"),new(new(2026,11,12),"Digital","US")],"BR",Today);Assert.Equal("DigitalUpcoming",ReleaseProjection.Resolve(v,"Released",false,Today).State);}
 [Fact]public void SeriesSummaryUsesNextEpisodeWithoutSeasons(){var v=ReleaseProjection.Summary(new{Status="In Production",NextEpisodeToAir=new{AirDate=new DateTime(2099,1,1),SeasonNumber=1,EpisodeNumber=1}},Today);Assert.Equal("Upcoming",v.State);}
 [Fact]public void SpiritLikeUndatedProductionIsNotUnknown(){var v=ReleaseProjection.Summary(new{Status="In Production"},Today);Assert.Equal("InProduction",v.State);Assert.Null(v.Next);}
 [Fact]public void MissingProviderIsUnavailable(){Assert.Equal("Unavailable",ReleaseProjection.Summary(null,Today).State);Assert.Equal("Unavailable",ReleaseProjection.Movie(null,"BR").State);}
}
