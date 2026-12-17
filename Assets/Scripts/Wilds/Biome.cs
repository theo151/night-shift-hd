using UnityEngine;

namespace NightShift.Wilds
{
    /// <summary>
    /// A region of the Wilds: the land around one district knot. Each biome sets its own landform, ground cover, rock,
    /// water, sky, moonlight, fog, clouds and weather, and the kind of outpost people built out there.
    /// </summary>
    public sealed class Biome
    {
        public string key, name, outpostName;
        // land (metres)
        public float hills = 70, ridges = 260, mountains = 620, terrace = 0, water = -12, warp = 380, valley = 1;
        // ground layers: .pbr stock names (StreamingAssets/Wilds), tile sizes in metres, tints (linear multipliers)
        public string[] layers; public float[] tiles; public Color[] tints; public float[] smooth;
        // scatter
        public float rocks = 1, columns = 1, grass = 1, monoliths = 1; public Color grassTint = new(.42f, .46f, .28f);
        // sky and air
        public Color skyTop, skyMid, skyBottom, fogAlbedo, moonColor;
        public float moonLux = 14, moonPitch = 24, moonYaw = -35, fogDistance = 650, fogBase = -14, fogTop = 260, exposure = 3.3f;
        public float clouds = .45f, cloudBottom = 1400, cloudRange = 1800, wind = 18; public bool cloudsOn = true;
        public float rain = .6f, snowLine = 99999;
        public Color outpostLight = new(1f, .62f, .32f), beacon = new(1f, .12f, .08f);

        public static Biome For(string district) => district switch
        {
            "lantern" => Highlands(),
            _ => null,   // the other districts get their own lands as they're built (Glass Desert, Cold Stack, ...)
        };

        /// <summary>Moss Highlands: black volcanic rock under thick moss, basalt columns along the rivers, waterfalls,
        /// heath on the plateaus and a wall of mountains; moonlit cloud and drifting mist; relay masts with red beacons.</summary>
        public static Biome Highlands() => new()
        {
            key = "highlands", name = "THE MOSS HIGHLANDS", outpostName = "RELAY",
            hills = 85, ridges = 300, mountains = 760, terrace = .55f, water = -10, warp = 420,
            layers = new[] { "Moss", "Heath", "Basalt", "Scree", "Mire", "Moss", "Snow" },
            tiles = new[] { 7f, 9f, 11f, 5f, 8f, 23f, 13f },
            tints = new[] { new Color(1.55f, 1.55f, 1.4f), new Color(1.45f, 1.45f, 1.45f), new Color(1.6f, 1.6f, 1.7f), new Color(1.4f, 1.4f, 1.45f), new Color(1.2f, 1.2f, 1.2f), new Color(1.2f, 1.35f, 1.1f), new Color(1, 1, 1.05f) },
            smooth = new[] { .3f, .25f, .62f, .45f, .8f, .3f, .7f }, snowLine = 360,
            rocks = 1.1f, columns = 1.2f, grass = 1.3f, monoliths = 1, grassTint = new Color(.62f, .7f, .38f),
            skyTop = new Color(.010f, .014f, .032f), skyMid = new Color(.055f, .072f, .105f), skyBottom = new Color(.028f, .033f, .04f),
            fogAlbedo = new Color(.40f, .48f, .60f), moonColor = new Color(.66f, .78f, 1f),
            moonLux = 58, moonPitch = 24, moonYaw = -38, fogDistance = 1900, fogBase = -14, fogTop = 260, exposure = 2.95f,
            clouds = .5f, cloudBottom = 1250, cloudRange = 1700, wind = 22, rain = .5f,
        };
    }
}
