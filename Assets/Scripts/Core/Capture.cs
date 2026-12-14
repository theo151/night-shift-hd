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

        public static IEnumerator CanvasView(string name,Canvas canvas)
        {
            var cam=Look.I.cam;
            if(!Requested(out var path))yield break;
            Directory.CreateDirectory(path);
            bool motion=Look.I.motion.active;Look.I.motion.active=false;
            var prev=cam.targetTexture;
            var target=new RenderTexture(1600,900,24);
            cam.targetTexture=target;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            for(int k=0;k<4;k++)cam.Render();
            var buffer=RenderTexture.active;RenderTexture.active=target;
            var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());
            RenderTexture.active=buffer;cam.targetTexture=prev;canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            target.Release();Destroy(target);Destroy(tex);Look.I.motion.active=motion;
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
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roadtest")>=0)
            {
                yield return CanvasView("Title",Screens.I.canvas);
                Game.I.NewNight(0);
                yield return new WaitForSecondsRealtime(1.5f); Screens.I.SkipScene();
                yield return new WaitForSecondsRealtime(2);
                yield return Until(()=>Screens.I.HasScene,105);
                Screens.I.SkipScene(); yield return new WaitForSecondsRealtime(1.2f);
                yield return CanvasView("District",Screens.I.canvas);
                Screens.I.PressFirst(); yield return Until(()=>Run.I.driving,12);
                var driver=Game.I.car;
                var origin=driver.transform.position;
                var train=City.I.trains[0];var last=train.transform.position;
                var starts=City.I.trains.ConvertAll(t=>t.transform.position);
                driver.control=false;driver.throttleIn=1;
                yield return new WaitForSeconds(2.6f);driver.throttleIn=0;
                Debug.Log($"[Road] driving={Run.I.driving}, travel={Vector3.Distance(origin,driver.transform.position)}, hails={Run.I.fares.offers.Count}, metro={Vector3.Distance(last,train.transform.position)}");
                yield return View("Drive");
                driver.ToggleFlight();driver.SetAltitude(18);
                yield return new WaitForSeconds(4);
                Debug.Log($"[Road] flying={driver.flying}, altitude={driver.transform.position.y}, fold={driver.fold}");
                yield return View("Lift");
                int moved=0;
                for(int i=0;i<starts.Count;i++)if(Vector3.Distance(starts[i],City.I.trains[i].transform.position)>1)moved++;
                Debug.Log($"[Road] trains moving over full check={moved}/{starts.Count}");
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rebuild")>=0){
                    Run.I.driving=false;Game.I.state=Game.State.Menu;driver.control=false;
                    Screens.I.Loading("The Drowned Mile","","District change test");
                    yield return Game.I.BuildWorld(2572,City.ThemeOf("drowned"));
                    Screens.I.Loaded();
                    yield return new WaitForSecondsRealtime(1);
                    Debug.Log("[Road] Rebuilt "+City.Th.key+" with "+City.I.trains.Count+" trains");
                }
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
            log.AppendLine($"{SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType} · {Screen.width}x{Screen.height}");
            yield return Shot("00_title", 3);
            Screens.I.Garage("paint"); yield return Shot("10_garage_paint", 2);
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
            Screens.I.Results("wreck", R.S, 40, 12, () => { }); yield return Shot("19_receipt", 1.5f);
            File.WriteAllText(Path.Combine(dir, "capture_log.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1);
            Application.Quit();
        }
    }
}


