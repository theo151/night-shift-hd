using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// BACKSEAT MODE: Twitch chat rides along as a passenger. Read-only and anonymous (no login, no tokens): the game
    /// joins the streamer's channel as a guest and listens.
    ///   • During every Red Light chat votes for a move by typing its number. Depending on the chaos level the vote is a
    ///     suggestion, a bonus (+1 if you agree with chat), or chat simply gets one of your three moves.
    ///   • !snack calms you (+1 COMPOSURE), !static rattles you (−1 COMPOSURE, chaos 2 only), !lights flickers the Night
    ///     Riders' warning lights, !who asks the question. Each has a cooldown so chat can't spam the driver.
    ///   • Optionally a small BACKSEAT feed shows what chat is saying on screen.
    /// </summary>
    public static class Backseat
    {
        public static bool Connected => client != null && client.connected;
        public static string Status => client == null ? "Off" : client.status;
        public static int Chaos => Mathf.Clamp(Save.D.backseatChaos, 0, 2);
        public static readonly string[] ChaosNames = { "SUGGESTIONS", "AGREE WITH CHAT: +1", "CHAT TAKES THE WHEEL" };
        static BackseatClient client;
        static Dictionary<string, int> votes; static int voteOptions; public static int[] Tally;
        static float snackCD, staticCD, lightsCD, whoCD;

        public static void Connect(string channel)
        {
            Disconnect();
            channel = (channel ?? "").Trim().TrimStart('#').ToLowerInvariant();
            if (channel.Length < 3) return;
            Save.D.backseatChannel = channel; Save.D.backseat = true; Save.Write();
            var go = new GameObject("Backseat"); UnityEngine.Object.DontDestroyOnLoad(go);
            client = go.AddComponent<BackseatClient>(); client.Begin(channel);
        }
        public static void Disconnect(bool remember = false)
        {
            if (client != null) { client.Stop(); UnityEngine.Object.Destroy(client.gameObject); client = null; }
            if (!remember && Save.D.backseat) { Save.D.backseat = false; Save.Write(); }
        }
        /// <summary>Reconnect at boot if the streamer left Backseat Mode on.</summary>
        public static void AutoConnect() { if (Save.D.backseat && !string.IsNullOrEmpty(Save.D.backseatChannel) && client == null) Connect(Save.D.backseatChannel); }

        public static void OpenVote(int options, string title)
        {
            if (!Connected || options <= 0) { Tally = null; return; }
            votes = new Dictionary<string, int>(); voteOptions = options; Tally = new int[options];
            client.Feed($"VOTE: type 1–{options}", title, "#9146FF");
        }
        public static void CloseVote() { votes = null; Tally = null; }

        // THE WAIT: chat yells !wait or !go
        static Dictionary<string, bool> waitGo;
        public static (int wait, int go) WaitGo { get { if (waitGo == null) return (0, 0); int w = 0, g = 0; foreach (var v in waitGo.Values) if (v) w++; else g++; return (w, g); } }
        public static void OpenWaitGo() { if (!Connected) return; waitGo = new Dictionary<string, bool>(); client.Feed("THE WAIT", "type !wait or !go", "#E8467C"); }
        public static void CloseWaitGo() { waitGo = null; }

        /// <summary>Main-thread handling of one chat message.</summary>
        internal static void OnChat(string user, string text)
        {
            text = text.Trim(); var lower = text.ToLowerInvariant();
            if (votes != null)
            {
                var t = lower.TrimStart('!', '#');
                if (t.Length >= 1 && t.Length <= 2 && int.TryParse(t, out int n) && n >= 1 && n <= voteOptions)
                {
                    votes[user] = n - 1; Tally = new int[voteOptions]; foreach (var v in votes.Values) Tally[v]++;
                    return;
                }
            }
            if (waitGo != null && (lower.StartsWith("!wait") || lower == "wait")) { waitGo[user] = true; return; }
            if (waitGo != null && (lower.StartsWith("!go") || lower == "go")) { waitGo[user] = false; return; }
            var sh = Shift.I; float now = Time.unscaledTime;
            if (lower.StartsWith("!snack") && sh != null && now > snackCD) { snackCD = now + 60; sh.Composure(1, $"SNACK FROM {user.ToUpperInvariant()}"); client.Feed(user, "passed a snack forward", "#2BB3A6"); return; }
            if (lower.StartsWith("!static") && sh != null && Chaos >= 2 && now > staticCD) { staticCD = now + 90; sh.Composure(-1, $"{user.ToUpperInvariant()} IS BACKSEAT DRIVING"); client.Feed(user, "is backseat driving", "#E8467C"); return; }
            if (lower.StartsWith("!lights") && now > lightsCD) { lightsCD = now + 20; for (int i = 0; i < 3; i++) NightRiders.Warn[i] = UnityEngine.Random.value; client.Feed(user, "touched the dashboard", "#FFC857"); return; }
            if (lower.StartsWith("!who") && now > whoCD && Hud.I != null) { whoCD = now + 45; Hud.I.Voice("STATIC", "Who's driving?", true); return; }
            if (Save.D.backseatFeed && !lower.StartsWith("!") && !lower.Contains("http") && !lower.Contains("www.")) client.Feed(user, text.Length > 64 ? text.Substring(0, 64) + "…" : text, null);
        }

        /// <summary>Parse one IRC line from Twitch. Returns (user, message) for chat, or nulls.</summary>
        public static (string user, string text) ParsePrivmsg(string line)
        {
            if (string.IsNullOrEmpty(line)) return (null, null);
            if (line.StartsWith("@")) { int sp = line.IndexOf(' '); if (sp < 0) return (null, null); line = line.Substring(sp + 1); }   // IRCv3 tags
            if (!line.StartsWith(":")) return (null, null);
            int bang = line.IndexOf('!'), pm = line.IndexOf(" PRIVMSG #", StringComparison.Ordinal);
            if (bang < 1 || pm < 0 || bang > pm) return (null, null);
            int colon = line.IndexOf(" :", pm + 10, StringComparison.Ordinal); if (colon < 0) return (null, null);
            return (line.Substring(1, bang - 1), line.Substring(colon + 2));
        }
    }

    /// <summary>The connection itself: a background thread reading Twitch IRC, handing chat to the main thread.</summary>
    public class BackseatClient : MonoBehaviour
    {
        public volatile bool connected; public volatile string status = "Connecting";
        readonly ConcurrentQueue<(string, string)> inbox = new(); Thread thread; volatile bool running; TcpClient tcp; string channel;
        RectTransform feed; float feedCD; readonly Queue<(string, string, string)> feedQ = new();

        public void Begin(string chan)
        {
            channel = chan; running = true; status = "Connecting to #" + chan;
            thread = new Thread(Loop) { IsBackground = true, Name = "Backseat" }; thread.Start();
        }
        public void Stop() { running = false; try { tcp?.Close(); } catch { } connected = false; }
        void OnDestroy() { Stop(); }

        void Loop()
        {
            int attempt = 0;
            while (running)
            {
                try
                {
                    using (tcp = new TcpClient())
                    {
                        tcp.ReceiveTimeout = 2000; tcp.Connect("irc.chat.twitch.tv", 6667);
                        var s = tcp.GetStream(); var w = new StreamWriter(s) { NewLine = "\r\n", AutoFlush = true }; var rd = new StreamReader(s);
                        w.WriteLine("PASS SCHMOOPIIE"); w.WriteLine("NICK justinfan" + new System.Random().Next(10000, 99999)); w.WriteLine("JOIN #" + channel);
                        while (running)
                        {
                            string line;
                            try { line = rd.ReadLine(); } catch (IOException) { if (!tcp.Connected) break; continue; }
                            if (line == null) break;
                            if (line.StartsWith("PING")) { w.WriteLine("PONG" + line.Substring(4)); continue; }
                            if (line.Contains(" JOIN #" + channel) || line.Contains(" 366 ")) { connected = true; status = "Connected to #" + channel; attempt = 0; continue; }
                            var (u, t) = Backseat.ParsePrivmsg(line); if (u != null) inbox.Enqueue((u, t));
                        }
                    }
                }
                catch (Exception e) { status = "Can't reach Twitch: " + e.Message; }
                connected = false;
                if (!running) break;
                attempt++; status = $"Reconnecting to #{channel}…"; Thread.Sleep(Mathf.Min(30000, 2000 * attempt));
            }
        }

        public void Feed(string who, string text, string col) { if (feedQ.Count < 6) feedQ.Enqueue((who, text, col)); }

        void Update()
        {
            int n = 0; while (n++ < 50 && inbox.TryDequeue(out var m)) Backseat.OnChat(m.Item1, m.Item2);
            feedCD -= Time.unscaledDeltaTime;
            if (feedQ.Count > 0 && feedCD <= 0) { feedCD = 2.2f; var (w, t, c) = feedQ.Dequeue(); ShowFeed(w, t, c); }
            if (feed != null) for (int i = feed.childCount - 1; i >= 0; i--)
            {
                var row = (RectTransform)feed.GetChild(i); var life = row.GetComponent<FeedLine>(); life.t += Time.unscaledDeltaTime;
                row.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(life.t / .3f) * Mathf.Clamp01((7 - life.t) / .8f);
                if (life.t > 7) Destroy(row.gameObject);
            }
        }
        class FeedLine : MonoBehaviour { public float t; }
        void ShowFeed(string who, string text, string col)
        {
            if (feed == null) feed = UI.Node(ShiftUI.Root, "Backseat feed", new Vector2(1, 0), new Vector2(-34, 236), new Vector2(520, 200), new Vector2(1, 0));
            var row = UI.Node(feed, "line", new Vector2(1, 0), Vector2.zero, new Vector2(520, 28), new Vector2(1, 0));
            row.gameObject.AddComponent<FeedLine>(); row.gameObject.AddComponent<CanvasGroup>().alpha = 0;
            var tw = UI.Hex("9146FF");
            ShiftUI.Outlined(UI.Txt(row, $"<color=#9146FF>BACKSEAT</color>  <color={col ?? "#efe6d8"}>{Sanitize(who).ToUpperInvariant()}</color>  {Sanitize(text)}", UI.Body, 16, UI.Paper, TextAnchor.LowerRight, new Vector2(1, 0), Vector2.zero, new Vector2(520, 28), new Vector2(1, 0)));
            for (int i = 0; i < feed.childCount; i++) ((RectTransform)feed.GetChild(i)).anchoredPosition = new Vector2(0, (feed.childCount - 1 - i) * 30);
            while (feed.childCount > 4) DestroyImmediate(feed.GetChild(0).gameObject);
        }
        static string Sanitize(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
    }

    /// <summary>The Backseat Mode setup screen, reached from the title: channel, chaos level, chat feed, connect.</summary>
    public class BackseatScreen : MonoBehaviour
    {
        Action back; InputField field; Text status, chaosTxt, feedTxt; float openT;
        public static void Open(Action onBack)
        {
            var layer = ShiftUI.Layer("Backseat setup", new Color(.012f, .02f, .03f, .92f));
            var s = layer.gameObject.AddComponent<BackseatScreen>(); s.back = onBack; s.Build(layer);
        }
        void Build(RectTransform layer)
        {
            var panel = Screens.Console(layer, "Backseat", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1100, 700), UI.Hex("9146FF"), new Vector2(.5f, .5f));
            UI.Slashes(panel, new Vector2(29, -29), UI.Hex("9146FF"), .85f);
            UI.Lbl(panel, "Streamer tools  //  Twitch", new Vector2(0, 1), new Vector2(76, -21), new Vector2(700, 22), UI.Hex("9146FF"), size: 14, track: .21f);
            UI.Txt(panel, "BACKSEAT MODE", UI.Disp, 68, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(25, -48), new Vector2(1000, 80));
            UI.Txt(panel, "Your chat rides in the back. They vote on your moves at every Red Light (type 1–8), yell !wait or !go outside a getaway, pass you snacks (!snack), rattle you (!static), poke the dashboard (!lights) and ask the question (!who). Read-only and anonymous: no login, no tokens.", UI.Body, 19, UI.Dim, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -129), new Vector2(1040, 90));
            UI.Lbl(panel, "Twitch channel", new Vector2(0, 1), new Vector2(28, -246), new Vector2(400, 20), UI.Paper, TextAnchor.UpperLeft, 13, null, .2f);
            field = MakeField(panel, new Vector2(28, -272), new Vector2(620, 56), Save.D.backseatChannel);
            UI.Button(panel, Backseat.Connected ? "Reconnect" : "Connect", new Vector2(0, 1), new Vector2(668, -272), new Vector2(190, 56), () => { Backseat.Connect(field.text); Sfx.Play("chime", .6f, 1.2f); }, true);
            UI.Button(panel, "Disconnect", new Vector2(0, 1), new Vector2(872, -272), new Vector2(200, 56), () => { Backseat.Disconnect(); Sfx.Play("tick", .5f, .8f); });
            status = UI.Txt(panel, "", UI.Mono, 16, UI.Paper, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(28, -344), new Vector2(1040, 24));
            UI.Button(panel, "Chaos level", new Vector2(0, 1), new Vector2(28, -400), new Vector2(380, 56), () => { Save.D.backseatChaos = (Save.D.backseatChaos + 1) % 3; Save.Write(); Sfx.Play("tick", .5f, 1.2f); });
            chaosTxt = UI.Txt(panel, "", UI.Body, 19, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(428, -400), new Vector2(640, 56));
            UI.Button(panel, "Chat feed", new Vector2(0, 1), new Vector2(28, -470), new Vector2(380, 56), () => { Save.D.backseatFeed = !Save.D.backseatFeed; Save.Write(); Sfx.Play("tick", .5f, 1.2f); });
            feedTxt = UI.Txt(panel, "", UI.Body, 19, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(428, -470), new Vector2(640, 56));
            UI.Button(panel, "Back", new Vector2(0, 0), new Vector2(28, 30), new Vector2(240, 56), Close);
            UI.Lbl(panel, "Esc  back", new Vector2(1, 0), new Vector2(-30, 46), new Vector2(300, 20), UI.Dim, TextAnchor.LowerRight, 12, new Vector2(1, 0), .1f);
        }
        static InputField MakeField(Transform parent, Vector2 pos, Vector2 size, string value)
        {
            var bg = UI.Img(parent, new Color(1, 1, 1, .06f), new Vector2(0, 1), pos, size); bg.raycastTarget = true;
            var text = UI.Txt(bg.transform, "", UI.Mono, 24, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(size.x - 36, size.y), new Vector2(0, .5f));
            text.supportRichText = false;
            var ph = UI.Txt(bg.transform, "your_channel", UI.Mono, 24, UI.Faint, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(size.x - 36, size.y), new Vector2(0, .5f));
            var f = bg.gameObject.AddComponent<InputField>(); f.textComponent = text; f.placeholder = ph; f.characterLimit = 25; f.text = value ?? "";
            f.contentType = InputField.ContentType.Alphanumeric; f.caretColor = UI.Amber; f.selectionColor = new Color(1, .59f, .36f, .35f);
            return f;
        }
        void Update()
        {
            openT += Time.unscaledDeltaTime;
            status.text = (Backseat.Connected ? "<color=#4FE38A>●</color>  " : "<color=#8fa3a0>●</color>  ") + Backseat.Status;
            chaosTxt.text = $"{Backseat.ChaosNames[Backseat.Chaos]}  <color=#8fa3a0><size=15>{(Backseat.Chaos == 0 ? "chat's favourite is highlighted" : Backseat.Chaos == 1 ? "chat's pick gets +1 if you choose it" : "chat gets one of your moves, !static unlocked")}</size></color>";
            feedTxt.text = Save.D.backseatFeed ? "ON  <color=#8fa3a0><size=15>chat messages appear on screen</size></color>" : "OFF";
            if (openT > .3f && Input.GetKeyDown(KeyCode.Escape)) Close();
            if (field.isFocused && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Backseat.Connect(field.text);
        }
        void Close() { var b = back; Destroy(gameObject); b?.Invoke(); }
    }
}
