using Robust.Shared.Prototypes;

namespace Content.Shared._TP.Maps.Components;

[RegisterComponent]
public sealed partial class TriesteComponent : Component
{
    [DataField]
    public EntProtoId StormWeather = "WeatherRain";
}
