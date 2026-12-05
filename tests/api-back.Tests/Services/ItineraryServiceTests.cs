using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Moq;
using proto_back.DTOs.Requests;
using proto_back.DTOs.Responses;
using proto_back.Interfaces.IServices;
using proto_back.Services;
using proto_back.Shared.Errors;
using proto_back.Tests.Support;

namespace proto_back.Tests.Services;

[Trait("Category", "Unit")]
public class ItineraryServiceTests
{
    private static IConfiguration ConfigWithGraphHopper(string? baseUrl = "http://graphhopper.test")
    {
        var values = new Dictionary<string, string?>();
        if (baseUrl is not null)
        {
            values["GraphHopper:BaseUrl"] = baseUrl;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static CreateItineraryRequest NewRequest(string start = "48.8566,2.3522", string end = "48.8606,2.3376")
    {
        return new CreateItineraryRequest { Start = start, End = end, MobilityProfile = MobilityProfile.Pedestrian };
    }

    [Fact]
    public async Task ComputeItineraryAsync_MissingGraphHopperBaseUrl_ThrowsAndNeverCallsGeocoding()
    {
        var geocoding = new Mock<IGeocodingService>();
        var service = new ItineraryService(ConfigWithGraphHopper(null), geocoding.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ComputeItineraryAsync(NewRequest()));

        geocoding.Verify(g => g.ResolvePointAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ComputeItineraryAsync_StartResolutionThrows_PropagatesAndNeverResolvesEnd()
    {
        var request = NewRequest();
        var geocoding = new Mock<IGeocodingService>();
        geocoding.Setup(g => g.ResolvePointAsync(request.Start))
            .ThrowsAsync(new ArgumentException("cannot resolve start"));

        var service = new ItineraryService(ConfigWithGraphHopper(), geocoding.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ComputeItineraryAsync(request));

        geocoding.Verify(g => g.ResolvePointAsync(request.End), Times.Never);
    }

    [Theory]
    [InlineData(MobilityProfile.Pedestrian, "walking")]
    [InlineData(MobilityProfile.Wheelchair, "wheelchair")]
    [InlineData(MobilityProfile.Crutches, "crutches")]
    [InlineData(MobilityProfile.Blind, "blind")]
    public void BuildUserJson_OnlyMobilityProfileSet_SendsOnlyTheEnginePreset(MobilityProfile profile, string expectedPreset)
    {
        var request = new CreateItineraryRequest { Start = "a", End = "b", MobilityProfile = profile };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.Single(node);
        Assert.Equal(expectedPreset, node["profile"]!.GetValue<string>());
    }

    [Fact]
    public void BuildUserJson_WheelchairWidthSet_SendsItAsEngineWidth()
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Wheelchair,
            WheelchairWidth = 0.8
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.Equal(0.8, node["width"]!.GetValue<double>());
    }

    [Fact]
    public void BuildUserJson_WheelchairWidthSet_UnderFrFrCulture_StillWritesInvariantDouble()
    {
        using var _ = new CultureScope("fr-FR");
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Wheelchair,
            WheelchairWidth = 0.8
        };

        var json = ItineraryService.BuildUserJson(request);

        Assert.Contains("\"width\":0.8", json);
    }

    [Theory]
    [InlineData(MobilityProfile.Pedestrian)]
    [InlineData(MobilityProfile.Crutches)]
    [InlineData(MobilityProfile.Blind)]
    public void BuildUserJson_WheelchairWidthOnOtherProfile_IsNotSent(MobilityProfile profile)
    {
        var request = new CreateItineraryRequest { Start = "a", End = "b", MobilityProfile = profile, WheelchairWidth = 0.8 };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.False(node.ContainsKey("width"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BuildUserJson_CrutchesWithCanClimbStairs_SendsTheOppositeAsAvoidStairs(bool canClimbStairs)
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Crutches,
            CanClimbStairs = canClimbStairs
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.True(node.ContainsKey("avoid_stairs"));
        Assert.Equal(!canClimbStairs, node["avoid_stairs"]!.GetValue<bool>());
        Assert.False(node.ContainsKey("can_take_stairs"));
    }

    [Theory]
    [InlineData(MobilityProfile.Pedestrian)]
    [InlineData(MobilityProfile.Wheelchair)]
    [InlineData(MobilityProfile.Blind)]
    public void BuildUserJson_CanClimbStairsOnOtherProfile_IsNotSent(MobilityProfile profile)
    {
        var request = new CreateItineraryRequest { Start = "a", End = "b", MobilityProfile = profile, CanClimbStairs = true };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.False(node.ContainsKey("can_take_stairs"));
        if (profile != MobilityProfile.Pedestrian)
        {
            Assert.False(node.ContainsKey("avoid_stairs"));
        }
    }

    [Fact]
    public void BuildUserJson_PedestrianPrefersStairs_AsksTheEngineToAvoidSlopes()
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Pedestrian,
            PathPreferences = PathPreference.Stairs
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.True(node["avoid_slopes"]!.GetValue<bool>());
        Assert.False(node.ContainsKey("avoid_stairs"));
    }

    [Fact]
    public void BuildUserJson_PedestrianPrefersSlopes_AsksTheEngineToAvoidStairs()
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Pedestrian,
            PathPreferences = PathPreference.Slopes
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.True(node["avoid_stairs"]!.GetValue<bool>());
        Assert.False(node.ContainsKey("avoid_slopes"));
    }

    [Fact]
    public void BuildUserJson_PedestrianPrefersStairsAndSlopes_SendsNoPreference()
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Pedestrian,
            PathPreferences = PathPreference.Stairs | PathPreference.Slopes
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.False(node.ContainsKey("avoid_stairs"));
        Assert.False(node.ContainsKey("avoid_slopes"));
    }

    [Theory]
    [InlineData(MobilityProfile.Wheelchair)]
    [InlineData(MobilityProfile.Crutches)]
    [InlineData(MobilityProfile.Blind)]
    public void BuildUserJson_PathPreferencesOnOtherProfile_AreNotSent(MobilityProfile profile)
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = profile,
            PathPreferences = PathPreference.Stairs
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.False(node.ContainsKey("avoid_stairs"));
        Assert.False(node.ContainsKey("avoid_slopes"));
    }

    // Champs pas encore gérés par le moteur : volontairement non transmis (voir le TODO de BuildUserJson).
    [Fact]
    public void BuildUserJson_FieldsNotHandledByTheEngineYet_AreNotSent()
    {
        var wheelchair = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Wheelchair,
            PhysicalStrength = PhysicalStrength.High,
            IsAccompanied = true
        };
        var pedestrian = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = MobilityProfile.Pedestrian,
            PathPreferences = PathPreference.WidePathways | PathPreference.LitStreets | PathPreference.Benches
        };

        var wheelchairNode = JsonNode.Parse(ItineraryService.BuildUserJson(wheelchair))!.AsObject();
        var pedestrianNode = JsonNode.Parse(ItineraryService.BuildUserJson(pedestrian))!.AsObject();

        Assert.Equal(new[] { "profile" }, wheelchairNode.Select(kvp => kvp.Key));
        Assert.Equal(new[] { "profile" }, pedestrianNode.Select(kvp => kvp.Key));
    }

    // Keys accepted by the engine's user profile (core-moteur, lib/CustomModel/UserProfile.cs).
    // The engine refuses any other key, so sending a key it does not know would turn every
    // itinerary of that profile into a 500.
    private static readonly HashSet<string> EngineProfileKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "profile", "preset", "name",
        "avoid_stairs", "stairs_penalty",
        "max_slope", "avoid_slopes",
        "has_wheels",
        "blindness",
        "width", "length",
        "max_speed",
        "distance_influence", "dimensions"
    };

    public static IEnumerable<object[]> FullRequests()
    {
        foreach (var profile in Enum.GetValues<MobilityProfile>())
        {
            foreach (var preferences in new[] { PathPreference.Stairs, PathPreference.Slopes, (PathPreference)31 })
            {
                foreach (var canClimbStairs in new[] { true, false })
                {
                    yield return new object[] { profile, preferences, canClimbStairs };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(FullRequests))]
    public void BuildUserJson_AnyRequest_OnlySendsKeysTheEngineKnows(MobilityProfile profile, PathPreference preferences, bool canClimbStairs)
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = profile,
            WheelchairWidth = 0.7,
            PhysicalStrength = PhysicalStrength.Low,
            IsAccompanied = true,
            CanClimbStairs = canClimbStairs,
            PathPreferences = preferences
        };

        var node = JsonNode.Parse(ItineraryService.BuildUserJson(request))!.AsObject();

        Assert.All(node, kvp => Assert.Contains(kvp.Key, EngineProfileKeys));
    }

    [Theory]
    [MemberData(nameof(FullRequests))]
    public void BuildUserJson_AnyRequest_IsAcceptedByTheEngine(MobilityProfile profile, PathPreference preferences, bool canClimbStairs)
    {
        var request = new CreateItineraryRequest
        {
            Start = "a",
            End = "b",
            MobilityProfile = profile,
            WheelchairWidth = 0.7,
            CanClimbStairs = canClimbStairs,
            PathPreferences = preferences
        };

        var parsed = AstreaEngine.UserProfile.Parse(JsonNode.Parse(ItineraryService.BuildUserJson(request)));

        Assert.NotNull(parsed);
    }

    [Fact]
    public async Task ComputeItineraryAsync_ProfileRefusedByTheEngine_IsNotTranslatedIntoAClientError()
    {
        var geocoding = new Mock<IGeocodingService>();
        geocoding.Setup(g => g.ResolvePointAsync(It.IsAny<string>())).ReturnsAsync(new PointResponse { Lat = 48.8566, Lng = 2.3522 });
        var service = new ItineraryService(ConfigWithGraphHopper(), geocoding.Object);
        var request = NewRequest();
        request.MobilityProfile = MobilityProfile.Wheelchair;
        // Refused by the engine before it calls GraphHopper. The API validation stops this value
        // earlier; the test stands for any rule that differs between the API and the engine.
        request.WheelchairWidth = 100;

        // Not an ApiException: the exception middleware answers 500 and logs it in error_logs.
        var exception = await Assert.ThrowsAnyAsync<Exception>(
            () => service.ComputeItineraryAsync(request));

        Assert.IsType<AstreaEngine.ProfileValidationException>(exception);
        Assert.IsNotAssignableFrom<ApiException>(exception);
    }

    [Fact]
    public void EngineErrorTranslator_ProfileValidationException_IsNotTranslated()
    {
        Assert.False(EngineErrorTranslator.TryTranslate(
            new AstreaEngine.ProfileValidationException("profile refused"), out var apiException));
        Assert.Null(apiException);
    }

    [Fact]
    public void EngineErrorTranslator_CoordinateError_BecomesAClientError()
    {
        var translated = EngineErrorTranslator.TryTranslate(
            new System.ComponentModel.DataAnnotations.ValidationException("Invalid coordinate format"),
            out var apiException);

        Assert.True(translated);
        Assert.Equal(400, apiException!.StatusCode);
    }

    [Fact]
    public void EngineErrorTranslator_OtherError_IsNotTranslated()
    {
        Assert.False(EngineErrorTranslator.TryTranslate(new ArgumentException("bug"), out var apiException));
        Assert.Null(apiException);
    }

    [Fact]
    public void ToEnginePreset_UnknownProfile_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ItineraryService.ToEnginePreset((MobilityProfile)42));
    }
}
