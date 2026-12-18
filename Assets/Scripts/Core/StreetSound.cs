using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public partial class Sfx
    {
        const float Tau = 2 * Mathf.PI;
        // Three brake voices and three lateral skid voices. Overlap tails on a quick re-entry.
        readonly AudioSource[] skids = new AudioSource[6];
        readonly int[] lastSkid = { -1, -1 };
        int currentSkid;
        float skidAge;
        bool squealing;
        float squealPitch = 1;
        readonly System.Random tyreVoice = new System.Random();
        AudioSource wetTyres, slip, wind, motorLoad, boostAir, growl, turbine;
        readonly AudioSource[] worldPool = new AudioSource[12];
        readonly AudioSource[] passBys = new AudioSource[5];
        readonly TrafficCar[] trackedTraffic = new TrafficCar[5];
        readonly List<(TrafficCar car, float distance)> nearbyTraffic = new();
        float nextTraffic, driveSpeed, drivePower, roadContact, liftDemand, slipPressure;
        int worldIndex;
        public static float WorldGain => Game.I && Game.I.state == Game.State.Drive ? 1 : .4f;

        void BuildStreetClips()
        {
            var random = new System.Random(4604);
            float White() => 2 * (float)random.NextDouble() - 1;
            float low = 0, high = 0, grit = 0;
            float Band(float fast, float slow)
            {
                high += (White() - high) * fast;
                low += (high - low) * slow;
                return high - low;
            }
            static float Osc(float t, float hz) => Mathf.Sin(Tau * t * hz);
            static float Decay(float t, float rate) => Mathf.Exp(-t * rate);

            // Integer-Hz partials complete whole cycles at the clip boundaries.
            // Tyres and airflow use crossfaded noise with no rhythmic amplitude modulation.
            clips["driveMotor"] = Make("Traction motor carrier", 2f, t =>
                .26f * Osc(t, 52) + .082f * Osc(t, 104) + .044f * Osc(t, 156) + .019f * Osc(t, 260));
            clips["motorLoad"] = Make("Traction inverter whine", 2f, t =>
                .18f * Osc(t, 156) + .067f * Osc(t, 312) + .028f * Osc(t, 468) + .012f * Osc(t, 780));
            clips["wetTyres"] = Make("Continuous wet tread", 8f, _ => .91f * Band(.42f, .05f), true);
            clips["slip"] = Make("Skidding tread and spray", 6.7f, _ =>
            {
                float texture = Band(.45f, .096f);
                grit += (texture - grit) * .12f;
                return texture * .5f + grit * 1.2f;
            }, true);
            clips["liftField"] = Make("Lift field pressure", 2f, t =>
                .22f * Osc(t, 48) + .098f * Osc(t, 96) + .035f * Osc(t, 192) + .018f * Osc(t, 384));
            // v9 engine: a real powertrain voice that sits above the rain. Integer-Hz partials loop cleanly; the firing-rate
            // ripple (8 Hz) gives it a pulse instead of a pure tone.
            clips["growl"] = Make("Powertrain growl", 2f, t =>
            {
                float ripple = .78f + .22f * Osc(t, 8);
                float h = .34f * Osc(t, 41) + .26f * Osc(t, 82) + .17f * Osc(t, 123) + .12f * Osc(t, 164) + .07f * Osc(t, 246) + .04f * Osc(t, 328);
                return h * ripple + .05f * Band(.3f, .04f);
            });
            // flight: no drivetrain at all, a turbine spinning up over a deep pressure hum
            clips["turbine"] = Make("Lift turbine", 2f, t =>
                (.21f * Osc(t, 53) + .13f * Osc(t, 106) + .055f * Osc(t, 159)) * (.92f + .08f * Osc(t, 3))
                + .035f * Osc(t, 424) + .018f * Osc(t, 636) + .21f * Band(.23f, .032f));
            // Each tyre has independent resonances, stick-slip pulses and broadband wet friction.
            float[] tones = { 780, 1080, 1390, 550, 850, 1160 };
            for (int i = 0; i < tones.Length; i++)
            {
                float y1 = 0, y2 = 0, z1 = 0, z2 = 0, hiss = 0;
                float tone = tones[i], ratio = 1.43f + .14f * i;
                float radius = i < 3 ? .996f : .991f;
                float pulse = 7 + 2.7f * i, flutter = 2.3f + .7f * i;
                clips["skid" + i] = Make("Wet tyre " + i, 3.6f, t =>
                {
                    float w = White();
                    hiss += .16f * (w - hiss);
                    float drift = .07f * Osc(t, flutter) + .035f * Osc(t, .91f) + .013f * Osc(t, pulse);
                    float f = tone * (1 + drift);
                    float y = w + 2 * radius * Mathf.Cos(Tau * f / SR) * y1 - radius * radius * y2;
                    float z = w + 1.98f * Mathf.Cos(Tau * (tone * ratio - 70 * drift) / SR) * z1 - .9801f * z2;
                    y2 = y1; y1 = y; z2 = z1; z1 = z;
                    float rasp = (.76f + .24f * Osc(t, pulse + Osc(t, .6f))) * (.84f + .16f * Osc(t, flutter));
                    return Mathf.Clamp((y * tone * .000008f + z * .006f) * rasp + hiss * (i < 3 ? .15f : .42f), -.95f, .95f);
                }, true);
            }
            // the cab's canopy: latch, a pneumatic sigh as it rises; and the heavy, sealed thunk as it shuts
            clips["doorOpen"] = Make("Canopy latch and lift", 1.1f, t =>
                .5f * Osc(t, 1900) * Decay(t, 160) + .35f * Band(.5f, .05f) * Decay(Mathf.Abs(t - .02f), 70)
                + .22f * Band(.35f, .02f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - .08f) / 1f)) + .12f * Osc(t, 70 + 40 * t) * Decay(t, 3));
            clips["doorShut"] = Make("Canopy seal thunk", .7f, t =>
                (.65f * Osc(t, 58) + .35f * Osc(t, 97) + .5f * Band(.25f, .03f)) * Decay(t, 13) + .25f * Osc(t, 2600) * Decay(Mathf.Abs(t - .012f), 220));
            // a failing tube: mains hum with its harmonics, and the tick-and-pop of a starter giving up
            clips["buzz"] = Make("Fluorescent ballast hum", 2f, t => .2f * Osc(t, 100) + .1f * Osc(t, 200) + .06f * Osc(t, 300) + .05f * Osc(t, 1200) + .02f * Band(.6f, .2f), true);
            clips["flickTick"] = Make("Starter tick", .12f, t => (.6f * Band(.7f, .1f) + .3f * Osc(t, 3100)) * Decay(t, 60));
            clips["wind"] = Make("Continuous cabin slipstream", 8.4f, _ => .88f * Band(.17f, .009f), true);
            clips["boostAir"] = Make("Booster pressure discharge", 7.2f, _ => .81f * Band(.46f, .03f), true);

            clips["kerb"] = Make("Kerb mount · rubber and spring", .29f, t =>
                (.30f * Osc(t, 77) + .32f * Band(.28f, .014f)) * (Decay(t, 23) + .37f * Decay(Mathf.Abs(t - .085f), 52)));
            clips["lift"] = Make("Lift field charge", 1.16f, t =>
            {
                float phase = Tau * (39 * t + 22 * t * t);
                float envelope = Mathf.Sin(Mathf.PI * t / 1.16f);
                return (.21f * Mathf.Sin(phase) + .053f * Mathf.Sin(phase * 2) + .27f * Band(.18f, .017f)) * envelope;
            });
            clips["land"] = Make("Pressure unload and strut compression", .77f, t =>
                .25f * Osc(t, 63) * Decay(t, 15) + (.32f * Band(.2f, .018f) + .075f * Mathf.Sin(Tau * (95 * t - 34 * t * t))) * Decay(t, 7));
            clips["turbo"] = Make("Drift exit boost discharge", .89f, t =>
                (.43f * Band(.42f, .037f) + .09f * Mathf.Sin(Tau * (100 * t + 43 * t * t))) * Mathf.Clamp01(t * 48) * Decay(t, 5));

            clips["vent"] = Make("Steam under pressure", 5.2f, t =>
                Band(.46f, .08f) * (.83f + .17f * Osc(t, 1.3f) + .11f * Osc(t, 3.7f)) + .045f * Osc(t, 420), true);
            clips["rail"] = Make("Metro bogies and traction gear", 5.6f, t =>
            {
                float joints = Mathf.Pow(Mathf.Max(0, Osc(t, 7.7f)), 8);
                return .14f * Osc(t, 51) + .12f * Osc(t, 89) + Band(.24f, .018f) * (.49f + .46f * joints);
            }, true);
            clips["plant"] = Make("District heating compressor", 6.3f, t =>
                .18f * Osc(t, 43) + .068f * Osc(t, 86) + .055f * Osc(t, 121) + Band(.12f,.009f) * (.62f + .2f * Osc(t, 2.5f)), true);
            clips["passBy"] = Make("Traffic tyre wash and distant motor", 3.7f, t =>
                .14f * Osc(t, 63) + .075f * Osc(t, 123) + .56f * Band(.25f, .02f), true);
            clips["market"] = Make("Market murmur and shutters", 8.8f, t =>
            {
                float voices = 0;
                for (int person = 0; person < 4; person++)
                {
                    float syllable = Mathf.Pow(Mathf.Max(0, Osc(t + person * .44f, 2.4f + person * .57f)), 1.4f);
                    float envelope = Mathf.Clamp01(Osc(t, .44f + person * .15f) + .25f);
                    float f = 118 + 47 * person + 7 * Osc(t, 1.8f + person);
                    voices += (Osc(t, f) * .043f + Osc(t, f * 2) * .021f + Osc(t, f * 3) * .011f) * syllable * envelope;
                }
                return voices + Band(.25f, .06f) * .32f;
            }, true);
            clips["fireBed"] = Make("Hot metal and fire crackle", 5.1f, t =>
            {
                float crackle = Mathf.Pow(Mathf.Abs(White()), 16) * White();
                return Band(.27f,.034f) * .40f + crackle * .24f;
            }, true);
        }

        static AudioSource Spatial(Transform parent, string label, float range)
        {
            var node = new GameObject(label);
            node.transform.SetParent(parent, false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 1.6f; source.maxDistance = range;
            source.spread = 32; source.dopplerLevel = 0; source.volume = 0;
            return source;
        }

        public static AudioSource AmbientSource(Transform parent, string sound, float pitch, float range)
        {
            if (!I || !I.clips.TryGetValue(sound, out var clip)) return null;
            var source = Spatial(parent, sound, range);
            source.loop = true; source.clip = clip; source.pitch = pitch;
            source.time = (parent.position.sqrMagnitude * .00681f + pitch * 6.1f) % clip.length;
            return source;
        }

        void WorldOneShot(string sound, Vector3 position, float volume, float pitch, float range)
        {
            if (!Look.I || !clips.TryGetValue(sound, out var clip) || (Look.I.cam.transform.position - position).sqrMagnitude >= range * range) return;
            int slot = worldIndex++ % worldPool.Length;
            for(int offset=0;offset<worldPool.Length;offset++)
            {
                int candidate=(slot+offset)%worldPool.Length;
                if(worldPool[candidate] && worldPool[candidate].isPlaying) continue;
                slot=candidate;
                break;
            }
            if (!worldPool[slot]) worldPool[slot] = Spatial(transform, "Street effect", range);
            var source = worldPool[slot];
            source.Stop(); source.clip = clip; source.pitch = pitch; source.maxDistance = range;
            source.transform.position = position; source.volume = Mathf.Clamp01(volume * Save.D.volume); source.Play();
        }

        void BuildVehicleLayers()
        {
            wetTyres = Loop(clips["wetTyres"], 0);
            slip = Loop(clips["slip"], 0);
            wind = Loop(clips["wind"], 0);
            motorLoad = Loop(clips["motorLoad"], 0);
            boostAir = Loop(clips["boostAir"], 0);
            growl = Loop(clips["growl"], 0); turbine = Loop(clips["turbine"], 0);
            for (int i = 0; i < skids.Length; i++) skids[i] = Loop(clips["skid" + i], 0);
        }

        static void SetLayer(AudioSource source, float gain, float pitch, float dt, float rate = 9)
        {
            float t = 1 - Mathf.Exp(-dt * rate);
            source.volume = Mathf.Lerp(source.volume, gain, t);
            source.pitch = Mathf.Lerp(source.pitch, pitch, t);
        }

        void MixVehicle(CabController cab, float volume, float dt)
        {
            static float Follow(float from, float to, float dt, float rate) =>
                Mathf.Lerp(from, to, 1 - Mathf.Exp(-dt * rate));

            float air = cab ? cab.fold : 0;
            driveSpeed = Follow(driveSpeed, cab ? cab.Speed : 0, dt, 9);
            drivePower = Follow(drivePower, cab ? Mathf.Abs(cab.throttleIn) : 0, dt, 6);
            liftDemand = Follow(liftDemand, cab && cab.climbIn ? 1 : 0, dt, 3.6f);
            float contact = cab && cab.veh.Grounded > 0 ? 1 : 0;
            roadContact = Follow(roadContact, contact, dt, contact > roadContact ? 8 : 3.4f);
            float slipAngle = cab ? Mathf.Abs(cab.SlipAngle) : 0;
            slipPressure = Follow(slipPressure, Mathf.InverseLerp(8, 43, slipAngle), dt, 7);
            float speed = driveSpeed;
            float ground = 1 - air;
            float boost = cab && cab.boosting ? 1 : 0;
            float flow = Mathf.InverseLerp(3, 60, speed);
            float rotation = Mathf.Pow(Mathf.Clamp01(speed / 76), .66f);
            float load = Mathf.Clamp01(.13f + drivePower * .79f);
            float field = Mathf.Clamp01(.16f + .42f * drivePower + .36f * liftDemand + .28f * flow);
            // v9 mix: the powertrain leads (louder than the rain), noise beds sit well under it. In the air the drivetrain
            // goes quiet and a turbine takes over, so flying sounds like a different machine.
            float squealK = 0;
            if (cab && !cab.flying)
            {
                float brakeBite = cab.brakeIn * Mathf.InverseLerp(4, 30, speed);              // stamp on the brakes at speed
                float drift = cab.drifting ? Mathf.InverseLerp(12, 40, slipAngle) : slipPressure * .6f;
                squealK = Mathf.Clamp01(Mathf.Max(brakeBite * .85f, drift)) * roadContact * Mathf.InverseLerp(3, 9, speed);
            }
            SetLayer(engine, volume * ground * (.16f + .26f * load + .1f * flow), .86f + 1.19f * rotation, dt, 6);
            SetLayer(growl, volume * ground * (.30f + .36f * load + .14f * flow), .7f + 1.05f * rotation + .08f * drivePower, dt, 7);
            SetLayer(motorLoad, volume * ground * (.03f + .12f * load + .06f * flow), .86f + 1.19f * rotation, dt, 6);
            SetLayer(wetTyres, volume * ground * roadContact * .22f * flow, .79f + .45f * flow, dt, 6);
            SetLayer(slip, volume * ground * roadContact * .25f * slipPressure * Mathf.InverseLerp(7, 24, speed), .94f + .24f * flow, dt, 8);
            int family = cab && (cab.drifting || slipAngle > 16) ? 1 : 0;
            skidAge += dt;
            if (squealK < .035f) squealing = false;
            if (squealK > .12f && (!squealing || (currentSkid / 3 != family && skidAge > .35f)))
            {
                int candidate = tyreVoice.Next(3);
                if (candidate == lastSkid[family]) candidate = (candidate + 1 + tyreVoice.Next(2)) % 3;
                lastSkid[family] = candidate;
                currentSkid = family * 3 + candidate;
                squealing = true;
                skidAge = 0;
                squealPitch = .90f + .18f * (float)tyreVoice.NextDouble();
            }
            float bend = .82f + .20f * squealK + .14f * flow + .08f * Mathf.Exp(-skidAge * 9);
            for (int i = 0; i < skids.Length; i++)
            {
                bool active = squealing && i == currentSkid;
                SetLayer(skids[i], active ? volume * ground * .54f * squealK : 0,
                    active ? squealPitch * bend : skids[i].pitch, dt, active ? 19 : 11);
            }
            SetLayer(thrust, volume * air * (.30f + .28f * field), .83f + .51f * field, dt, 4);
            SetLayer(turbine, volume * air * (.22f + .34f * field), .82f + .52f * field, dt, 3);
            SetLayer(wind, volume * (.18f * flow * flow + air * (.08f + .14f * field)), .82f + .40f * flow, dt, 4);
            SetLayer(boostAir, volume * boost * .51f, .96f + .21f * flow, dt, boost > 0 ? 7 : 5);
        }

        void MixTraffic(CabController cab, float volume, float dt)
        {
            if (!Look.I) return;
            var eye = Look.I.cam.transform.position;
            if (Time.unscaledTime >= nextTraffic)
            {
                nextTraffic = Time.unscaledTime + .25f;
                nearbyTraffic.Clear();
                if (Traffic.I)
                {
                    foreach (var driver in Traffic.I.cars)
                    {
                        if (!driver || !driver.isActiveAndEnabled) continue;
                        float distance = (driver.transform.position - eye).sqrMagnitude;
                        if (distance < 49 * 49) nearbyTraffic.Add((driver, distance));
                    }
                }
                nearbyTraffic.Sort((a, b) => a.distance.CompareTo(b.distance));
                for (int slot = 0; slot < trackedTraffic.Length; slot++)
                    trackedTraffic[slot] = slot < nearbyTraffic.Count ? nearbyTraffic[slot].car : null;
            }
            for (int slot = 0; slot < passBys.Length; slot++)
            {
                var driver = trackedTraffic[slot];
                var voice = passBys[slot];
                if (!driver)
                {
                    if (voice) voice.volume = 0;
                    continue;
                }
                if (!voice)
                {
                    voice = passBys[slot] = AmbientSource(transform, "passBy", .88f + slot * .039f, 47);
                    voice.Play();
                }
                voice.transform.position = driver.transform.position + Vector3.up * .3f;
                var relative = driver.rb.linearVelocity - (cab ? cab.rb.linearVelocity : Vector3.zero);
                float doppler = Mathf.Clamp(Vector3.Dot(relative, (eye - voice.transform.position).normalized), -65, 65);
                float speed = Mathf.Clamp01(driver.rb.linearVelocity.magnitude / 22);
                SetLayer(voice, (.18f + .50f * speed) * volume, (.77f + speed * .54f) * 343 / (343 - doppler), dt);
            }
        }
    }

    public sealed class StreetSound : MonoBehaviour
    {
        AudioSource source;
        float gain, next;
        public static void Add(Transform parent, string sound, Vector3 position, float gain, float range, float pitch = 1)
        {
            var audio = Sfx.AmbientSource(parent, sound, pitch, range);
            if (!audio) return;
            audio.transform.localPosition = position;
            var sceneSound = audio.gameObject.AddComponent<StreetSound>();
            sceneSound.source = audio;
            sceneSound.gain = gain;
        }

        void Update()
        {
            if (Time.unscaledTime < next || !Look.I) return;
            next = Time.unscaledTime + .23f;
            float range = source.maxDistance;
            bool near = (Look.I.cam.transform.position - transform.position).sqrMagnitude < range * range;
            if (near && !source.isPlaying) source.Play();
            else if (!near && source.isPlaying) source.Pause();
            source.volume = gain * Save.D.volume * Sfx.WorldGain;
        }
    }
}
