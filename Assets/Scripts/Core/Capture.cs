using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Verification mode: NightShift.exe -nscapture &lt;folder&gt; walks the game like a player (title, garage tabs, the
    /// intro scene, the district card, driving with the HUD and a passenger, a Halcyon hail, a street encounter with a
    /// dice check, world views, flight, the chapter end, Moss's pit, the route, the receipt), saving screenshots with
    /// frame-time stats, then quits.
    /// </summary>
    public class Capture : MonoBehaviour
    {
        string dir; readonly StringBuilder log = new();
        public static bool Requested(out string dir)
        {
            var a = System.Environment.GetCommandLineArgs(); dir = null;
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-nscapture") { dir = a[i + 1]; return true; }
            return false;
        }
        public static void Begin(string dir) { var go = new GameObject("Capture"); DontDestroyOnLoad(go); var c = go.AddComponent<Capture>(); c.dir = dir; Directory.CreateDirectory(dir); c.StartCoroutine(c.Tour()); }

        IEnumerator Shot(string name, float settle = 2f)
        {
            float t = 0; int n = 0; float worst = 0;
            while (t < settle) { yield return null; t += Time.unscaledDeltaTime; n++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"), 1);
            log.AppendLine($"{name}: {n / settle:0.0} fps avg, worst frame {worst * 1000:0} ms, state {Game.I.state}");
            yield return null; yield return null;
        }
        void Cam(Vector3 p, Vector3 at, float fov = 60) { ChaseCam.I.enabled = false; var c = Look.I.cam; c.transform.position = p; c.transform.LookAt(at); c.fieldOfView = fov; }
        IEnumerator Until(System.Func<bool> f, float max) { float t = 0; while (!f() && t < max) { t += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator View(string name)
        {
            var camera=Look.I.cam;
            var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            var previous=camera.targetTexture;
            camera.targetTexture=target;
            yield return new WaitForSecondsRealtime(2);
            yield return new WaitForEndOfFrame();
            for(int sample=0;sample<10;sample++)
            {
                camera.Render();
                yield return new WaitForEndOfFrame();
            }
            var active=RenderTexture.active;
            RenderTexture.active=target;
            var frame=new Texture2D(1600,900,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,1600,900),0,0);
            frame.Apply();
            RenderTexture.active=active;
            camera.targetTexture=previous;
            target.Release(); Destroy(target);
            File.WriteAllBytes(Path.Combine(dir,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log("[NightShift] Saved "+name);
        }

        IEnumerator Tour()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-studio")>=0)
            {
                var look=Look.I;
                look.motion.active=false;look.fog.enabled.Override(false);
                look.sky.top.Override(Color.white);look.sky.middle.Override(Color.white);look.sky.bottom.Override(Color.white);
                look.exposure.fixedExposure.Override(5.3f);look.sky.exposure.Override(3.8f);GameObject.Find("Moon").GetComponent<Light>().color=Color.white;GameObject.Find("Moon").GetComponent<Light>().intensity=85;
                GameObject.Find("Moon").GetComponent<Light>().transform.rotation=Quaternion.Euler(50,140,0);
                var mb=new MeshBuilder();
                mb.Box(Mats.City("PaintWhite"),new Vector3(-80,-.2f,-80),new Vector3(80,0,80));mb.Bake("Stage",transform);
                foreach(var l in Cab.I.GetComponentsInChildren<Light>()) l.enabled=false;
                void Photo(Vector3 from,float lens)
                {
                    look.cam.transform.position=from;look.cam.transform.LookAt(new Vector3(0,.77f,0));look.cam.fieldOfView=lens;
                }
                Photo(new Vector3(11,1.58f,10),12);
                yield return View("Studio");
                Photo(new Vector3(-7,2,-8),18);
                yield return View("Rear");
                Photo(new Vector3(10,1,0),21);
                yield return View("Side");
                Application.Quit(); yield break;
            }
            yield return new WaitForSecondsRealtime(3);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-frameqa") >= 0)
            {
                yield return PerformanceTour();
                Application.Quit();
                yield break;
            }
            bool afterlight=System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-afterlight") >= 0;
            if (afterlight || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-glassline") >= 0)
            {
                yield return Glassline(afterlight);
                File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roadtest")>=0)
            {
                bool pressureTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-pressuretest") >= 0;
                if (pressureTest) Save.D.volume = .8f;
                yield return Shot("Title", 1);
                Game.I.NewNight(0);
                yield return new WaitForSecondsRealtime(1.5f); Screens.I.SkipScene();
                yield return new WaitForSecondsRealtime(2);
                yield return Until(()=>Screens.I.HasScene,105);
                Screens.I.SkipScene(); yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot("District", 1);
                Screens.I.PressFirst(); yield return Until(()=>Run.I.driving,12);
                var driver=Game.I.car;
                var origin=driver.transform.position;
                var train=City.I.trains[0];var last=train.transform.position;
                var starts=City.I.trains.ConvertAll(t=>t.transform.position);
                driver.control=false;driver.throttleIn=1;
                yield return new WaitForSeconds(2.6f);driver.throttleIn=0;
                Debug.Log($"[Road] driving={Run.I.driving}, travel={Vector3.Distance(origin,driver.transform.position)}, hails={Run.I.fares.offers.Count}, metro={Vector3.Distance(last,train.transform.position)}");
                yield return Shot("Drive");
                driver.ToggleFlight();driver.SetAltitude(18);
                yield return new WaitForSeconds(4);
                Debug.Log($"[Road] flying={driver.flying}, altitude={driver.transform.position.y}, fold={driver.fold}");
                yield return Shot("Lift");
                if (pressureTest) yield return TestVehicle(driver);
                int moved=0;
                for(int i=0;i<starts.Count;i++)if(Vector3.Distance(starts[i],City.I.trains[i].transform.position)>1)moved++;
                Debug.Log($"[Road] trains moving over full check={moved}/{starts.Count}");
                var courier = Fares.I.offers.Find(o => o.story != null && o.spot.pad == null);
                if (courier != null && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-damagetest") >= 0)
                {
                    var position = courier.spot.pos;
                    driver.Place(position, Vector3.forward);
                    ChaseCam.I.Snap();
                    yield return Until(() => Fares.I.active != null, 5);
                    Debug.Log($"[Road] Opening courier boarded={Fares.I.active?.pax.id == "pim"}");
                    Crash.I.Feel(new Crash.Hit { point = driver.transform.TransformPoint(new Vector3(.45f,.66f,2.12f)), normal = -Vector3.forward, severity = 18 });
                    Crash.I.SetHealth(.1f);
                    var cab = driver.transform.position;
                    Cam(cab + new Vector3(4.7f, 2.15f, 4.8f), cab + Vector3.up * 1.05f, 46);
                    yield return Shot("DamagedCab");
                    Crash.I.Repair();
                    yield return Shot("RepairedCab");
                    Cam(new Vector3(82, 2.15f, 91), new Vector3(103, 10.5f, 112), 61);
                    Hud.I.Show(false);
                    yield return Shot("TideGauge");
                    if (pressureTest)
                    {
                        Cam(new Vector3(80, 2.3f, 103), new Vector3(70, 4.5f, 117), 59);
                        yield return Shot("HeatingMain", 3);
                    }
                }
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rebuild")>=0){
                    Run.I.driving=false;Game.I.state=Game.State.Menu;driver.control=false;
                    Screens.I.Loading("The Drowned Mile","","District change test");
                    yield return Game.I.BuildWorld(2572,City.ThemeOf("drowned"));
                    Screens.I.Loaded();
                    yield return new WaitForSecondsRealtime(1);
                    Debug.Log("[Road] Rebuilt "+City.Th.key+" with "+City.I.trains.Count+" trains");
                }
                File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
                Application.Quit();yield break;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsviews")>=0)
            {
                Screens.I.ClearAll(); Hud.I.Show(false);
                Look.I.motion.active=false;
                var cab=Game.I.car.transform.position;
                Cam(cab+new Vector3(5.5f,1.16f,5.5f),cab+new Vector3(0,.79f,0),25);
                yield return View("T42");
                Cam(cab+new Vector3(-2,1.5f,-6),cab+new Vector3(0,1,1),46);
                yield return View("Cab");
                Cam(cab+new Vector3(-3.65f,1.4f,-7.25f),cab+new Vector3(-.72f,2.24f,2),42);
                yield return View("Promenade");
                Cam(new Vector3(85,1.69f,91),new Vector3(84,6.8f,134),48);
                yield return View("Boulevard");
                Cam(new Vector3(99,2.3f,79),new Vector3(64,15,122),57);
                yield return View("Hall");
                Cam(new Vector3(78,1.88f,83),new Vector3(102,7,109),54);
                yield return View("Market");
                Cam(new Vector3(9*City.P,67,8*City.P),new Vector3(10*City.P,30,10*City.P),58);
                yield return View("North");
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-promenade")>=0){Application.Quit();yield break;}
                Cam(new Vector3(86,2,91), new Vector3(90,4,119),56);
                yield return View("NightLine");
                Cam(new Vector3(87,3,101),new Vector3(86,9,120),47);
                yield return View("Parade");
                Cam(new Vector3(87,3.35f,94),new Vector3(97,4.4f,102),44);
                yield return View("Transit");
                var ad=City.I.spotView;var normal=City.I.spotNormal;
                Cam(ad+normal*12+Vector3.down*2-Vector3.Cross(normal,Vector3.up)*4,ad-Vector3.up,48);
                yield return View("Campaign");
                yield return View("CampaignB");
                Cam(ad+normal*10+Vector3.down*5+Vector3.Cross(normal,Vector3.up)*9,ad+Vector3.Cross(normal,Vector3.up)*12-Vector3.up*2,58);
                yield return View("Arcade");
                Cam(new Vector3(86,70,86),new Vector3(220,32,220),58);
                yield return View("Skyline");
                var vane=GameObject.Find("Wind vanes");
                if(vane) {
                    var loc=vane.transform.position;
                    Cam(loc+new Vector3(11,8,-16),loc+Vector3.up*4,49);
                    yield return View("Lantern");
                }
                Cam(new Vector3(2*City.P+5,52,1.5f*City.P),new Vector3(3*City.P+30,73,3*City.P),60);
                yield return View("Exchange");
                var metro=City.I.trains[0];
                metro.enabled=false;
                metro.transform.position=new Vector3(7*City.P-2.1f,12.2f,City.P*1.5f+24);
                var front=metro.transform.position;
                Cam(front+new Vector3(5.8f,3.1f,10),front+new Vector3(0,1.8f,-3.5f),39);
                yield return View("Metro");
                var people=Peds.I;
                var corner=new Vector3(97,City.Kerb,City.P+12.16f);
                for(int index=0;index<4;index++)
                {
                    var resident=people.Spawn(Peds.Walkers[index],corner+Vector3.forward*(index-1.5f)*1.07f,Quaternion.LookRotation(Vector3.left));
                    resident.clip=index%2==0?"Talk":"Idle";
                }
                Cam(corner+new Vector3(-4.65f,1.52f,-.47f),corner+Vector3.up,38);
                yield return View("Residents");
                Cam(corner+new Vector3(-1.54f,1.67f,.25f),corner+new Vector3(0,1.51f,.535f),32);
                yield return View("Portrait");
                Cam(corner+new Vector3(-1.3f,1.58f,1.81f),corner+new Vector3(0,1.54f,1.605f),30);
                yield return View("Face");
                Application.Quit(); yield break;
            }
            log.AppendLine($"{SystemInfo.graphicsDeviceName} ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â· {SystemInfo.graphicsDeviceType} ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â· {Screen.width}x{Screen.height}");
            yield return Shot("00_title", 3);
            Screens.I.Garage("paint"); yield return Shot("10_garage_paint", 2);
            var clearances=new string[4];
            for(int i=0;i<clearances.Length;i++)
                clearances[i]=((Cab.I.WorkshopTireBottom(i)-GarageStudio.Center.y-GarageStudio.DeckHeight)*1000).ToString("F1");
            Debug.Log("[Workshop QA] tire-to-deck clearances in mm: "+string.Join(", ",clearances));
            GarageStudio.I.View(1); yield return Shot("10b_garage_tire_contact",1.5f);
            Screens.I.Garage("up"); yield return Shot("11_garage_tuning", 1);
            Screens.I.Garage("crew"); yield return Shot("12_garage_crew", 1);
            Screens.I.Settings(() => Screens.I.Title()); yield return Shot("12b_settings", 1);
            Game.I.NewNight(0);
            yield return Shot("13_intro", 2.5f);
            for (int i = 0; i < 4; i++) { Screens.I.SendMessage("Update", SendMessageOptions.DontRequireReceiver); yield return null; }
            Screens.I.SkipScene();
            yield return new WaitForSecondsRealtime(2);
            yield return Until(() => Screens.I.HasScene, 40);   // the Lantern Row scene, after the district loads
            yield return Shot("14_scene_lantern", 2.5f);
            Screens.I.SkipScene(); yield return new WaitForSecondsRealtime(.5f); yield return Shot("15_district_card", 2);
            Screens.I.PressFirst();
            yield return Until(() => Run.I.driving, 10);
            var R = Run.I; var car = R.car; var P = City.P;
            car.control = false; ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            car.throttleIn = 1; yield return new WaitForSecondsRealtime(2.2f); car.throttleIn = .35f;
            Hud.I.Voice("INSOMNIA", "If you watch long enough, you can see the vines grow. Not much, but enough.", true);
            Hud.I.Pop("NEAR MISS", "+25", "#ffb000");
            yield return Shot("01_drive_hud", 1.6f);
            log.AppendLine($"  run: chapter {R.S.di} {R.ThemeId} quota {R.Quota} offers {R.fares.offers.Count} pads {R.fares.pads.Count} hull {R.S.hull}/{R.S.hullMax}");
            car.throttleIn = 0; car.brakeIn = 1; yield return new WaitForSecondsRealtime(1.2f); car.brakeIn = 0;
            // a passenger: board the nearest kerb hail directly
            if (R.fares.offers.Count > 0)
            {
                var o = R.fares.offers.Find(x => x.spot.pad == null) ?? R.fares.offers[0];
                car.Place(o.spot.pos, Vector3.forward); yield return new WaitForSecondsRealtime(.3f); car.rb.linearVelocity = Vector3.zero;
                yield return Until(() => R.fares.active != null, 4);
                ChaseCam.I.Snap(); car.throttleIn = .5f; yield return new WaitForSecondsRealtime(1.5f); car.throttleIn = 0;
                yield return Shot("02_fare", 1.2f);
            }
            // a Halcyon hail
            R.heat.heat = 2.2f; var hs = D.Arr("HAILS"); R.heat.hail = new Heat.Hail { def = hs[0], t = 11, diffs = new[] { 10, 11, 9 } }; Hud.I.Hail(R.heat.hail, R.S, i => { });
            yield return Shot("03_hail", 1.2f);
            R.heat.Answer(0, R.S); yield return Shot("03b_hail_roll", 2.2f);
            R.heat.Reset(); Hud.I.CloseHail();
            // a street encounter (the fence: talk, a check and a shop)
            car.rb.linearVelocity = Vector3.zero; car.throttleIn = 0; car.brakeIn = 1;
            object ev = null; foreach (var e in D.Arr("ENCOUNTERS")) if (D.S(e, "npc") != null) { ev = e; break; }
            if (ev != null)
            {
                R.enc.BeginScene(ev, how => { });
                yield return Shot("04_encounter_walkin", 2.2f);
                yield return Until(() => R.enc.active != null && R.enc.active.phase == "talk", 6);
                yield return Shot("04b_encounter_talk", 2.5f);
                yield return new WaitForSecondsRealtime(6);
                yield return Shot("04c_encounter_opts", .5f);
                var firstNode=R.enc.active?.node;
                if(Screens.I.PressEncounterChoiceForCapture(0))
                {
                    yield return Shot("04d_encounter_roll",1);
                    yield return Until(()=>R.enc.active!=null && R.enc.active.node!=firstNode,6);
                    var node=R.enc.active?.node;
                    var success=D.G(D.G(ev,"nodes"),"esc");
                    var failure=D.G(D.G(ev,"nodes"),"escHurt");
                    Debug.Log($"[Dispatch QA] actual encounter roll resolved: {(node==success?"success":node==failure?"failure":"unexpected")}");
                    yield return Shot("04e_encounter_response",.8f);
                }
                R.enc.Abort(); Hud.I.Show(true);
            }
            car.brakeIn = 0; car.frozen = false;
            Hud.I.Show(false);
            Cam(new Vector3(3 * P + 7.6f, 1.7f, 2 * P + 30), new Vector3(3 * P - 2, 4, 2 * P + 75)); yield return Shot("05_street");
            Cam(new Vector3(2 * P + 2, 16, 2 * P + 2), new Vector3(2 * P + 60, 4, 2 * P + 30), 62); yield return Shot("06_junction");
            Cam(new Vector3(1 * P, 70, 1 * P), new Vector3(3.5f * P, 10, 3.5f * P), 62); yield return Shot("07_rooftops");
            var cp = car.transform.position; var cf = car.transform.forward; var cr = car.transform.right;
            Cam(cp + cf * 5.5f + cr * 3.2f + Vector3.up * 1.2f, cp + Vector3.up * .8f, 40); yield return Shot("08_cab");
            Cam(cp - cf * 6.5f - cr * 2.5f + Vector3.up * 1.6f, cp + Vector3.up * .7f, 42); yield return Shot("08b_cab_rear");
            Cam(cp - cf * 7.5f + Vector3.up * 2.2f, cp + Vector3.up * .8f, 40); yield return Shot("08c_cab_behind");
            // close-ups of the shell, then the cockpit (first-person view)
            Cam(cp + cf * 2.6f + cr * 2.0f + Vector3.up * .9f, cp + Vector3.up * .55f, 38); yield return Shot("08d_cab_close");
            if (Cab.I.cockpit != null) { Hud.I.Show(true); ChaseCam.I.enabled = true; ChaseCam.I.view = 3; ChaseCam.I.Snap(); yield return Shot("08e_cockpit", 1.0f); }
            ChaseCam.I.view = 0;
            Hud.I.Show(true); ChaseCam.I.enabled = true; ChaseCam.I.Snap();
            car.lift = 1; car.ToggleFlight(); car.SetAltitude(36); yield return new WaitForSecondsRealtime(4f);
            car.throttleIn = .6f; car.steerIn = .3f; yield return new WaitForSecondsRealtime(2.5f); car.steerIn = 0;
            yield return Shot("09_flight", 1.0f);
            car.throttleIn = 0;
            Game.I.TogglePause(); yield return Shot("09b_pause", 1); Game.I.TogglePause();
            // the end of the chapter
            R.EndDistrict();
            yield return Shot("16_chapter_end", 2.5f);
            Screens.I.SkipScene(); yield return Shot("17_pit", 2);
            Screens.I.PressFirst(); Screens.I.PressLast(); yield return Shot("18_route", 2);
            Debug.Log($"[Dispatch QA] pit installed a part={R.S.mods.Count>0}");
            Screens.I.PressFirst();
            Debug.Log($"[Dispatch QA] first route option selected={R.S.order[1]}");
            yield return Until(()=>Screens.I.HasScene,75);
            if(Screens.I.HasScene) yield return Shot("18b_next_district_story",1.7f);
            Screens.I.Results("wreck", R.S, 40, 12, () => { }); yield return Shot("19_receipt", 1.5f);
            File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }

        IEnumerator TestVehicle(CabController driver)
        {
            driver.ToggleFlight();
            yield return Until(() => !driver.flying && driver.veh.Grounded >= 2, 12);
            Debug.Log($"[Pressure] Landed={!driver.flying && driver.veh.Grounded >= 2}, y={driver.transform.position.y:0.00}");

            var heading = Quaternion.Euler(0, 35, 0) * Vector3.forward;
            var approach = new Vector3(4.2f, .04f, City.P + 37);
            for (int offset = 18; offset <= 57; offset += 3)
            {
                var candidate = new Vector3(approach.x, approach.y, City.P + offset);
                if (Physics.BoxCast(candidate + Vector3.up * .84f, new Vector3(1.1f, .37f, 1.25f), heading,
                    Quaternion.LookRotation(heading), 15, (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12), QueryTriggerInteraction.Ignore)) continue;
                approach = candidate;
                break;
            }
            driver.Place(approach, heading);
            ChaseCam.I.Snap();
            yield return new WaitForSeconds(.45f);
            int hull = Run.I.S.hull;
            float crossing = driver.transform.position.x;
            float rise = driver.transform.position.y;
            bool touchedPavement = Physics.Raycast(new Vector3(10, 3, City.P + 47), Vector3.down, out var surfaceHit, 4,
                1 << 10, QueryTriggerInteraction.Ignore) && surfaceHit.collider.TryGetComponent<PavementSurface>(out _);
            var contacts = driver.gameObject.AddComponent<Reclaim.Diag.Hits>();
            driver.rb.linearVelocity = heading * 12;
            driver.throttleIn = .25f;
            for (float elapsed = 0; elapsed < 1.36f; elapsed += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                crossing = Mathf.Max(crossing, driver.transform.position.x);
                rise = Mathf.Max(rise, driver.transform.position.y);
            }
            Debug.Log($"[Pressure] Mounted kerb={touchedPavement && crossing > City.Road + .14f}, x={crossing:0.00}, y={rise:0.00}, start z={approach.z:0.0}, hull={hull}->{Run.I.S.hull}, contacts={contacts.log}");
            Destroy(contacts);

            driver.Place(new Vector3(-120, .04f, -136), Vector3.forward);
            driver.rb.linearVelocity = Vector3.forward * 34;
            driver.throttleIn = .77f; driver.steerIn = .66f; driver.driftIn = true;
            float maxSlip = 0, charge = 0;
            bool transferred = false;
            void ExitBoost(string name, float value) { if (name == "driftBoost") transferred = true; }
            driver.OnEvent += ExitBoost;
            for (float elapsed = 0; elapsed < 1.85f; elapsed += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                maxSlip = Mathf.Max(maxSlip, Mathf.Abs(driver.SlipAngle));
                charge = Mathf.Max(charge, driver.driftCharge);
            }
            driver.driftIn = false; driver.steerIn = 0;
            yield return new WaitForSeconds(1.25f);
            driver.OnEvent -= ExitBoost;
            Debug.Log($"[Pressure] Drift peak={maxSlip:0.0}ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â°, charge={charge:P0}, exit boost={transferred}, settled slip={driver.SlipAngle:0.0}ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â°");
            driver.throttleIn = 0;

            var samples = new float[1024];
            float rms = 0;
            for (int frame = 0; frame < 12; frame++)
            {
                AudioListener.GetOutputData(samples, 0);
                float energy = 0;
                foreach (float sample in samples) energy += sample * sample;
                rms = Mathf.Max(rms, Mathf.Sqrt(energy / samples.Length));
                yield return null;
            }
            Debug.Log($"[Pressure] Audio output RMS={rms:0.00000}, master={Save.D.volume:0.00}, DSP={AudioSettings.dspTime:0.00}");
            var wall = new GameObject("Impact test wall");
            wall.layer = 10;
            wall.transform.position = new Vector3(-120, 2, -101);
            wall.AddComponent<BoxCollider>().size = new Vector3(15, 5, 1.4f);
            hull = Run.I.S.hull;
            driver.Place(new Vector3(-120, .03f, -112), Vector3.forward);
            driver.rb.linearVelocity = Vector3.forward * 18;
            yield return Until(() => Run.I.S.hull < hull, 2);
            Debug.Log($"[Pressure] Wall still damages hull={Run.I.S.hull < hull}, hull={hull}->{Run.I.S.hull}");
            Destroy(wall);
            Run.I.S.hull = hull;
            Crash.I.Repair();
        }

        IEnumerator PerformanceTour()
        {
            var meter = Look.I.cam.gameObject.AddComponent<PerformanceCapture>();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Look.I.SetQuality(3);
            yield return new WaitForSecondsRealtime(1);
            Screens.I.Garage();
            yield return meter.Measure("Garage first entry", 4);
            yield return Shot("Garage", .1f);
            bool designRestored=Screens.I.VerifyGarageBuildForCapture();
            Debug.Log($"[Workshop QA] design save and restore={designRestored}");
            yield return Shot("Custom build", .45f);
            Save.D.cabDesign=CabDesign.Preset(2);
            Screens.I.Garage("body");
            yield return Shot("Breakwater build", .45f);
            Save.D.cabDesign=Save.D.ReadDesignSlot(0);
            Screens.I.Garage("paint");
            yield return Shot("Workshop finishes", .35f);
            Screens.I.Title();
            yield return new WaitForSecondsRealtime(.8f);
            Screens.I.Garage();
            yield return meter.Measure("Garage return", 3);
            Game.I.NewNight(0, true);
            yield return Until(() => Run.I != null && Run.I.driving, 25);
            var car = Run.I.car;
            car.control = false;
            var profile = Look.I.profile;
            var grade = GradeLab.I.Mode;
            bool native = Array.IndexOf(Environment.GetCommandLineArgs(), "-frame-native") >= 0;
            void Graphics(int quality)
            {
                Look.I.SetQuality(quality);
                if (native)
                {
                    Look.I.hdCam.allowDeepLearningSuperSampling=false;
                    Look.I.hdCam.allowDynamicResolution=false;
                }
            }
            bool diagnosis = Array.IndexOf(Environment.GetCommandLineArgs(), "-framecompare") >= 0;

            car.throttleIn=.31f;
            yield return Until(() => car.transform.position.x>198, 6);
            car.throttleIn=0;
            car.brakeIn=.8f;
            yield return Until(() => car.Speed<2, 4);
            car.brakeIn=0;
            yield return Until(() => Run.I.fares.active != null, 5);
            Debug.Log($"[Workshop QA] drive inherits custom body={Save.D.Design.body}, paint={Save.D.Design.paint}, wing={Save.D.Design.wing}");
            Debug.Log($"[Performance] operations HUD passenger {Run.I.fares.active?.pax.name ?? "awaiting fare"}");
            void PlaceDrive()
            {
                Encounters.I.Abort();
                car.Place(new Vector3(206,City.SkylineHeight+.1f,City.SkylineZ),Vector3.right);
                car.rb.linearVelocity=Vector3.right*12;
                car.throttleIn=.52f;
                ChaseCam.I.Snap();
            }
            for(int pass=0; pass<(diagnosis?3:1); pass++)
            {
                Graphics(pass==1?2:3);
                GradeLab.I.Select(pass==2?0:grade);
                PlaceDrive();
                yield return new WaitForSecondsRealtime(1);
                if (pass==0) meter.StartListening();
                yield return meter.Measure($"Driving pass {pass}", 6, () =>
                {
                    bool approachingEnd = car.transform.position.x > 365;
                    car.brakeIn = approachingEnd ? .85f : 0;
                    car.throttleIn = approachingEnd ? 0 : .52f;
                });
                if (pass==0)
                {
                    meter.SaveListening(Path.Combine(dir,"Driving.wav"));
                    yield return Shot("Driving",.1f);
                }
            }

            Graphics(3);
            GradeLab.I.Select(grade);
            car.Place(new Vector3(225,59,City.SkylineZ+68),Vector3.forward);
            car.lift=1;
            car.ToggleFlight();
            car.SetAltitude(59);
            car.throttleIn=1;
            car.rb.linearVelocity=Vector3.forward*13;
            ChaseCam.I.Snap();
            meter.StartListening();
            yield return meter.Measure("Flying", 7);
            meter.SaveListening(Path.Combine(dir,"Flying.wav"));
            yield return Shot("Flying",.1f);

            Encounters.I.Abort();
            car.Place(new Vector3(6,0,City.P+40),Vector3.forward);
            ChaseCam.I.Snap();
            var scene = D.Arr("ENCOUNTERS").Find(e => !string.IsNullOrEmpty(D.S(e,"npc")));
            Encounters.I.BeginScene(scene,null);
            meter.StartListening();
            yield return meter.Measure("Encounter entry and portrait", 5);
            yield return Until(() => Screens.I.HasEncounterChoices, 15);
            meter.SaveListening(Path.Combine(dir,"Random encounter.wav"));
            if(Screens.I.HasEncounterChoices)
            {
                yield return meter.Measure("Encounter choices", 4);
                yield return Shot("Encounter",.1f);
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-frame-passes") >= 0)
                {
                    var look = Look.I;
                    var reflection = look.ssr.tracing.value;
                    var reflectionMode = look.ssr.mode.value;
                    look.ssr.mode.Override(UnityEngine.Rendering.HighDefinition.RayTracingMode.Performance);
                    look.ssr.tracing.Override(UnityEngine.Rendering.HighDefinition.RayCastingMode.Mixed);
                    yield return new WaitForSecondsRealtime(.6f);
                    yield return meter.Measure("Probe: full-resolution mixed reflections", 2);
                    look.ssr.tracing.Override(reflection);
                    look.ssr.mode.Override(reflectionMode);
                    look.ao.rayTracing.Override(false);
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return meter.Measure("Probe: screen-space AO", 2);
                    look.ao.rayTracing.Override(true);
                    look.fog.enableVolumetricFog.Override(false);
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return meter.Measure("Probe: volumetrics cost", 2);
                    look.fog.enableVolumetricFog.Override(true);
                    look.gi.enable.Override(false);
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return meter.Measure("Probe: diffuse GI cost", 2);
                    look.gi.enable.Override(true);
                }
            }
            Encounters.I.Abort();
            File.WriteAllText(Path.Combine(dir,"capture_log.txt"), log.ToString());
        }

        IEnumerator Glassline(bool afterlight)
        {
            yield return Shot("Title", 1);
            if (afterlight) Debug.Log($"[Last Light QA] title world camera disabled={!Look.I.cam.enabled}");
            if (afterlight)
            {
                Debug.Log($"[Afterlight QA] default look={GradeLab.Names[GradeLab.I.Mode]}");
                for(int frame=0;frame<30;frame++)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"Title frame {frame:00}.png"));
                    yield return new WaitForSecondsRealtime(1f/15);
                }
                Screens.I.Settings(Screens.I.Title);
                yield return Shot("Settings",.8f);
                Screens.I.Garage();
                yield return Shot("Garage",1.0f);
                Screens.I.Title();
            }
            Game.I.NewNight(0, true);
            yield return Until(() => Run.I && Run.I.driving, 20);
            var car=Game.I.car;
            if (afterlight)
            {
                Game.I.TogglePause();
                yield return Shot("Pause",.7f);
                Game.I.TogglePause();
            }
            car.control=false;
            car.throttleIn=.31f;
            yield return Until(() => car.transform.position.x>198, 6);
            car.throttleIn=0;
            car.brakeIn=.8f;
            yield return Until(() => car.Speed<2, 4);
            car.brakeIn=0;
            yield return Until(() => Fares.I.active!=null, 5);
            Debug.Log($"[Glassline QA] boarded={Fares.I.active?.pax.name}, destination={Fares.I.active?.dest.name}, x={car.transform.position.x:0.0}");

            int faresBefore=Run.I.S.fares;
            bool inside=false, operationShot=false;
            for (float t=0;t<30 && Run.I.S.fares==faresBefore;t+=Time.deltaTime)
            {
                float dist=City.SkylineEast.x-car.transform.position.x;
                float stop=car.Speed*car.Speed/14f+3;
                car.throttleIn=dist>stop?.61f:0;
                car.brakeIn=dist>stop?0:.83f;
                if (car.transform.position.x is >289 and <312 && car.transform.position.y>44) inside=true;
                if (afterlight && !operationShot && dist < 151)
                {
                    operationShot = true;
                    yield return Shot("Iona operation",.13f);
                }
                yield return null;
            }
            car.throttleIn=car.brakeIn=0;
            Debug.Log($"[Glassline QA] drove tunnel={inside}, fare completed={Run.I.S.fares>faresBefore}, x={car.transform.position.x:0.0}, y={car.transform.position.y:0.0}");
            if(afterlight) yield return Shot("Operation HUD",.4f);
            car.rb.linearVelocity=Vector3.zero;
            car.ToggleFlight();
            car.SetAltitude(55);
            yield return Until(() => car.transform.position.y>53.5f, 8);
            bool lifted=car.flying && car.transform.position.y>53.5f;
            yield return Shot("East court flight", 1.4f);
            car.ToggleFlight();
            yield return Until(() => !car.flying && car.veh.Grounded>=2, 13);
            Debug.Log($"[Glassline QA] took off={lifted}, landed={!car.flying && car.veh.Grounded>=2}, height={car.transform.position.y:0.0}");
            if (afterlight && City.I.HasRelay)
            {
                yield return Until(()=>Fares.I.active?.dest.name=="KESTREL RELAY",3.0f);
                Debug.Log($"[Afterlight QA] next fare={Fares.I.active?.pax.name}, destination={Fares.I.active?.dest.name}");
            }
            Hud.I.Show(false);
            car.Place(new Vector3(218,City.SkylineHeight,City.SkylineZ),Vector3.right);
            Cam(new Vector3(205,50.2f,117.6f),new Vector3(273,55.3f,132.3f),55);
            if (GradeLab.I)
            {
                for (int mode=0;mode<GradeLab.Names.Length;mode++)
                {
                    GradeLab.I.Select(mode);
                    yield return Shot(GradeLab.Names[mode], 1.7f);
                }
                GradeLab.I.Select(0);
            }
            Cam(new Vector3(244,53.5f,112),new Vector3(302,65.2f,128),58);
            yield return Shot("Transfer tower");
            car.Place(new Vector3(287,City.SkylineHeight,City.SkylineZ+.9f),Vector3.right);
            Cam(new Vector3(278,48.55f,124.2f),new Vector3(322,49.5f,129.5f),57);
            yield return Shot("Tower bore");
            Cam(new Vector3(219,68,161),new Vector3(294,46,120),63);
            yield return Shot("Upper districts");
            Cam(new Vector3(216,74,103),new Vector3(297,102,128),75);
            yield return Shot("Habitat crowns");
            ChaseCam.I.enabled=true;
            car.lift=1;
            car.Place(new Vector3(City.SkylineWest.x,0,City.SkylineZ+35),Vector3.back);
            car.ToggleFlight();
            car.SetAltitude(57);
            yield return Until(() => car.transform.position.y>55, 13);
            bool ascended=car.flying && car.transform.position.y>55;
            yield return FlyOver(car,City.SkylineWest,19);
            car.ToggleFlight();
            yield return Until(() => !car.flying && car.veh.Grounded>=2, 13);
            var position=car.transform.position;
            Debug.Log($"[Glassline QA] ground ascent={ascended}, west court arrival={!car.flying && Vector3.Distance(position,City.SkylineWest)<5.7f}, touchdown={position}");
            if (afterlight) yield return Afterlight(car);
        }

        IEnumerator FlyOver(CabController car, Vector3 target, float timeout)
        {
            for(float t=0;t<timeout && car.flying;t+=Time.deltaTime)
            {
                var toPad=Vector3.ProjectOnPlane(target-car.transform.position,Vector3.up);
                var forward=Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized;
                var horizontal=Vector3.ProjectOnPlane(car.rb.linearVelocity,Vector3.up);
                float alignment=Vector3.SignedAngle(forward,toPad,Vector3.up);
                bool clear=toPad.magnitude>horizontal.magnitude*.55f+2.4f;
                car.steerIn=clear?Mathf.Clamp(alignment/22,-.8f,.8f):0;
                car.throttleIn=clear && Mathf.Abs(alignment)<26?Mathf.Lerp(.29f,.62f,Mathf.InverseLerp(15,65,toPad.magnitude)):0;
                car.brakeIn=car.throttleIn>0?0:1;
                if (toPad.magnitude<3.8f && horizontal.magnitude<1.6f) break;
                yield return null;
            }
            car.throttleIn=car.steerIn=0;
            car.brakeIn=1;
        }

        IEnumerator Afterlight(CabController car)
        {
            bool installed=City.I.HasRelay;
            var pad=City.RelayPad;
            var from=pad+new Vector3(3,8,-59);
            Cam(from,pad+new Vector3(0,14,22),63);
            if (GradeLab.I) GradeLab.I.Select(GradeLab.DefaultMode);
            yield return Shot("Kestrel Relay");
            Cam(new Vector3(697,134,62),new Vector3(301,62,213),53);
            yield return Shot("Airborne skyline");
            var residence=GameObject.Find("Kestrel residences");
            bool visible=installed && residence && System.Array.Exists(residence.GetComponentsInChildren<MeshRenderer>(),r=>r.enabled);
            Debug.Log($"[Afterlight QA] relay={installed}, far architecture enabled={visible}, distance={Vector3.Distance(Look.I.cam.transform.position,pad):0}");
            if (installed)
            {
                ChaseCam.I.enabled=true;
                var origin=City.SkylineEast;
                var facing=Vector3.ProjectOnPlane(pad-origin,Vector3.up).normalized;
                car.Place(origin,facing);
                car.lift=1;
                car.brakeIn=1;
                car.ToggleFlight();
                car.SetAltitude(149);
                yield return Until(()=>car.transform.position.y>145,13);
                yield return FlyOver(car,pad,23);
                car.ToggleFlight();
                yield return Until(()=>!car.flying && car.veh.Grounded>=2,16);
                Debug.Log($"[Afterlight QA] relay landing={!car.flying && Vector3.Distance(car.transform.position,pad)<6}, touchdown={car.transform.position}");
                yield return Shot("Relay touchdown",.5f);
            }

            Encounters.I.Reset();
            car.ResumeFromScene();
            car.control=false;
            ChaseCam.I.enabled=true;
            ChaseCam.I.view=3;
            car.Place(new Vector3(City.P-2.5f,.03f,City.P+25),Vector3.forward);
            car.brakeIn=1;
            Hud.I.Show(true);
            yield return new WaitForSeconds(3.8f);
            car.brakeIn=0;
            car.throttleIn=.60f;
            ChaseCam.I.Snap();
            Hud.I.Show(true);
            if(GradeLab.I) GradeLab.I.Select(0);
            yield return Shot("Cockpit driving",1.35f);
            Hud.I.Show(true);
            Debug.Log($"[Last Light QA] cockpit visible={Cab.I.cockpit.activeInHierarchy}, speed={car.SpeedKmh:0} km/h");
            ChaseCam.I.view=0;
            car.throttleIn=0;

            var deckSample=new Vector3(10*City.P+2,31.65f,-30);
            bool emptyLane=true, solidDeck=false;
            foreach(var hit in Physics.RaycastAll(deckSample,Vector3.forward,12,1<<10,QueryTriggerInteraction.Ignore))
                if(hit.collider.name.StartsWith("Expressway")) emptyLane=false;
            foreach(var hit in Physics.RaycastAll(deckSample,Vector3.down,1.4f,1<<10,QueryTriggerInteraction.Ignore))
                if(hit.collider.name=="Expressway road surface") solidDeck=true;
            Debug.Log($"[Last Light QA] expressway lane air clear={emptyLane}, visible deck solid={solidDeck}");

            var corner=new Vector3(City.Road,0,City.P+City.Road);
            var heading=(Vector3.right+Vector3.forward).normalized;
            var trafficObject=Traffic.I?Traffic.I.gameObject:null;
            var peopleObject=Peds.I?Peds.I.gameObject:null;
            if(trafficObject) trafficObject.SetActive(false);
            if(peopleObject) peopleObject.SetActive(false);
            Run.I.S.hull=Run.I.S.hullMax;
            Crash.I.Repair();
            Encounters.I.Reset();
            car.ResumeFromScene();
            car.control=false;
            var cornerContacts=car.gameObject.AddComponent<Reclaim.Diag.Hits>();
            car.Place(corner-heading*6,heading);
            int before=Run.I.S.hull;
            car.brakeIn=0; car.throttleIn=.15f;
            car.rb.linearVelocity=heading*13;
            yield return Until(()=>Vector3.Dot(car.transform.position-corner,heading)>1.6f,1.6f);
            Debug.Log($"[Afterlight QA] diagonal kerb crossed={Vector3.Dot(car.transform.position-corner,heading)>1.6f}, hull={before}->{Run.I.S.hull}, y={car.transform.position.y:0.00}, contacts={cornerContacts.log}");
            Destroy(cornerContacts);
            if(trafficObject) trafficObject.SetActive(true);
            if(peopleObject) peopleObject.SetActive(true);

            car.Place(new Vector3(6,0,City.P+40),Vector3.forward);
            car.rb.linearVelocity=Vector3.forward*2.4f;
            var eventData=D.Arr("ENCOUNTERS").Find(e=>!string.IsNullOrEmpty(D.S(e,"npc")));
            if (eventData!=null)
            {
                ChaseCam.I.enabled=true;
                Encounters.I.BeginScene(eventData,null);
                var anchored=car.transform.position;
                yield return Shot("Street encounter",3);
                yield return Until(() => Screens.I.HasEncounterChoices, 22);
                Debug.Log($"[Glassline QA] encounter responses visible={Screens.I.HasEncounterChoices}, actor portrait rendered={Screens.I.HasEncounterPortrait}");
                if (Screens.I.HasEncounterChoices)
                {
                    yield return Shot("Encounter choices", .3f);
                    int cash = Run.I.S.cash;
                    bool paid = Screens.I.PickEncounterChoiceForCapture(text => text.Contains("¢40"));
                    yield return Until(() => Run.I.S.cash != cash, 2);
                    Debug.Log($"[Glassline QA] encounter cash response selected={paid}, cash={cash}->{Run.I.S.cash}");
                }
                Debug.Log($"[Afterlight QA] encounter drift={Vector3.Distance(anchored,car.transform.position):0.000} m, parked={car.rb.isKinematic}");
                Encounters.I.Abort();
            }

            car.Place(new Vector3(-150,55,-150),Vector3.forward);
            car.lift=1;
            car.control=false;
            car.ToggleFlight();
            car.SetAltitude(55);
            car.throttleIn=1;
            car.brakeIn=0;
            yield return new WaitForSeconds(5.5f);
            Debug.Log($"[Last Light QA] cruise test {Vector3.ProjectOnPlane(car.rb.linearVelocity,Vector3.up).magnitude*3.6f:0} km/h (target {CabController.CruiseAirSpeed*3.6f:0})");

            Hud.I.Show(false);
            if (GradeLab.I) GradeLab.I.Select(0);
            ChaseCam.I.enabled=true;
            car.Place(new Vector3(6,0,City.P+25),Vector3.forward);
            ChaseCam.I.Snap();
            Crash.I.SetHealth(.10f);
            car.rb.linearVelocity=Vector3.forward*22;
            car.throttleIn=.34f;
            yield return new WaitForSeconds(.65f);
            var moving=car.transform;
            Cam(moving.TransformPoint(new Vector3(5.9f,2.60f,5.60f)),moving.position+Vector3.up*1.0f,54);
            yield return Shot("Engine plume in motion",.20f);
            Debug.Log($"[Afterlight QA] fire test speed={car.SpeedKmh:0} km/h");
            Crash.I.Repair();
        }
    }
}


