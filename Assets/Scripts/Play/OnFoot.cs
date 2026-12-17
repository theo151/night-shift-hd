using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>
    /// First person on foot: you before you're a cab. Mouse or right stick to look, WASD or left stick to walk,
    /// Shift or L3 to hurry, E / X (Square) to use what you're looking at. Head-bob, wet footsteps, a small centre mark
    /// and a Cyberpunk-style prompt plate for whatever's in reach. The game hands control back to the cab when you climb in.
    /// </summary>
    public class OnFoot : MonoBehaviour
    {
        public static OnFoot I;
        /// <summary>A cutscene (getting into the cab) owns the camera: no walking, no look, no camera placement.</summary>
        public bool Cinematic;
        public static bool Active => I != null;
        CharacterController cc; Camera cam; float yaw, pitch, bob, stepT, vy; AudioClip[] steps; AudioSource foot;
        RectTransform ui; Text promptText; Image promptKey, dot; Text keyText; GameObject promptRoot;
        Interactable focus; Action<Interactable> onUse;
        const float EyeH = 1.64f, Walk = 2.6f, Run = 4.6f, Reach = 2.6f;

        public static OnFoot Begin(Vector3 at, float yawDeg, Action<Interactable> use)
        {
            if (I) I.End();
            var go = new GameObject("Driver (on foot)"); go.layer = 2;
            var f = go.AddComponent<OnFoot>(); I = f; f.onUse = use;
            f.cc = go.AddComponent<CharacterController>(); f.cc.height = 1.78f; f.cc.radius = .32f; f.cc.center = new Vector3(0, .89f, 0); f.cc.stepOffset = .35f; f.cc.slopeLimit = 50;
            go.transform.position = at; f.yaw = yawDeg;
            f.cam = Look.I.cam; if (ChaseCam.I) ChaseCam.I.enabled = false;
            f.cam.nearClipPlane = .05f; f.cam.fieldOfView = 74;
            f.steps = new AudioClip[8]; for (int i = 0; i < 8; i++) f.steps[i] = Resources.Load<AudioClip>($"Foley/step_{i:00}");
            f.foot = go.AddComponent<AudioSource>(); f.foot.spatialBlend = 0; f.foot.playOnAwake = false;
            f.BuildUI();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            return f;
        }

        public void End()
        {
            if (ui) Destroy(ui.gameObject);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (I == this) I = null;
            Destroy(gameObject);
        }

        // ---- a waypoint over something (your cab): a diamond and a label on screen, with the distance
        Transform markT; RectTransform markRt; Text markText;
        public void Mark(Transform t, string label)
        {
            markT = t; if (!markRt && t)
            {
                markRt = UI.Node(ui, "Marker", new Vector2(0, 0), Vector2.zero, new Vector2(200, 60), new Vector2(.5f, 0));
                var d = UI.Img(markRt, UI.Gold, new Vector2(.5f, 0), Vector2.zero, new Vector2(18, 18), new Vector2(.5f, 0)); d.sprite = Resources.Load<Sprite>("UIArt/diamond");
                markText = UI.Txt(markRt, "", UI.PxB, 16, UI.Gold, TextAnchor.LowerCenter, new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(240, 24), new Vector2(.5f, 0), .2f);
            }
            if (markRt) { markRt.gameObject.SetActive(t != null); if (markText) markText.text = label ?? ""; markLabel = label; }
        }
        string markLabel;
        void MarkTick()
        {
            if (!markRt || !markT) return;
            var wp = markT.position + Vector3.up * 2.4f; var sp = cam.WorldToScreenPoint(wp);
            bool show = sp.z > 0 && !Choosing && !focusOn; markRt.gameObject.SetActive(show);
            if (!show) return;
            var scaler = (RectTransform)ui; float k = scaler.rect.height / Screen.height;
            markRt.anchoredPosition = new Vector2(sp.x * k, sp.y * k);
            float dist = Vector3.Distance(transform.position, markT.position);
            markText.text = $"{markLabel}  {Mathf.RoundToInt(dist)} M"; markRt.localScale = Vector3.one * (dist < 5 ? .7f : 1);
        }

        // ---- face to face: the camera settles on whoever you're talking to
        Transform focusOn; float focusK;
        public void Focus(Transform head) { focusOn = head; Look.I?.FocusOn(head); }

        // ---- dialogue choices: up to four rows under the line, keys 1-4, arrows/d-pad + Enter/A, or the mouse
        RectTransform choiceRoot; readonly List<(Image back, Text text)> choiceRows = new(); System.Action<int> choiceCb; int choiceSel; float choiceOpen;
        public bool Choosing => choiceCb != null;
        string[] choiceText;
        public void Choose(string[] options, System.Action<int> cb)
        {
            if (choiceRoot) Destroy(choiceRoot.gameObject); choiceRows.Clear();
            choiceRoot = UI.Node(ui, "Choices", new Vector2(.5f, 0), new Vector2(230, 150), new Vector2(980, options.Length * 66), new Vector2(.5f, 0));
            for (int i = 0; i < options.Length; i++)
            {
                var back = UI.Img(choiceRoot, Color.white, new Vector2(0, 1), new Vector2(0, -i * 66), new Vector2(980, 58), new Vector2(0, 1));
                back.sprite = Resources.Load<Sprite>("UIArt/choice_row"); back.type = Image.Type.Sliced;
                var num = UI.Txt(back.transform, (i + 1).ToString(), UI.Num2, 30, UI.Gold, TextAnchor.MiddleCenter, new Vector2(0, .5f), new Vector2(14, 0), new Vector2(40, 50), new Vector2(0, .5f));
                var tx = UI.Txt(back.transform, options[i], UI.Dialogue ? UI.Dialogue : UI.Body, 22, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(64, 0), new Vector2(900, 54), new Vector2(0, .5f));
                tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 15; tx.resizeTextMaxSize = 22;
                int k = i; var btn = back.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.onClick.AddListener(() => Pick(k));
                choiceRows.Add((back, tx));
            }
            choiceText = options; choiceCb = cb; choiceSel = 0; choiceOpen = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void Pick(int k)
        {
            if (choiceCb == null || choiceOpen < .7f) return;
            var cb = choiceCb; choiceCb = null; if (choiceRoot) Destroy(choiceRoot.gameObject); choiceRows.Clear();
            Sfx.Play("confirm", .5f); cb(k);
        }
        void ChoiceTick()
        {
            if (choiceCb == null) return; choiceOpen += Time.unscaledDeltaTime; int n = choiceRows.Count;
            var nav = Controls.Nav; if (Input.GetKeyDown(KeyCode.DownArrow) || nav.y < 0) { choiceSel = (choiceSel + 1) % n; Sfx.Play("tick", .25f, 1.4f); }
            if (Input.GetKeyDown(KeyCode.UpArrow) || nav.y > 0) { choiceSel = (choiceSel - 1 + n) % n; Sfx.Play("tick", .25f, 1.4f); }
            for (int k = 0; k < n && k < 9; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) { Pick(k); return; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Controls.PadDown(0)) { Pick(choiceSel); return; }
            // the highlighted row is a bright ribbon: its text turns to dark ink and drops its colour tags, or it can't be read
            for (int k = 0; k < n; k++)
            {
                var (back, tx) = choiceRows[k]; bool on = k == choiceSel;
                back.sprite = Resources.Load<Sprite>(on ? "UIArt/choice_row_sel" : "UIArt/choice_row");
                tx.text = on ? System.Text.RegularExpressions.Regex.Replace(choiceText[k], "</?color[^>]*>", "") : choiceText[k];
                tx.color = on ? UI.Ink : UI.Paper;
                var num = back.transform.GetChild(0).GetComponent<Text>(); if (num) num.color = on ? UI.Ink : UI.Gold;
            }
        }

        /// <summary>Dev and cutscene helper: stand somewhere, facing a yaw.</summary>
        public void Teleport(Vector3 p, float yawDeg) { cc.enabled = false; transform.position = p; cc.enabled = true; yaw = yawDeg; pitch = 0; }
        public void SetPitch(float deg) { pitch = deg; }
        /// <summary>Use an interactable as if you'd pressed E on it.</summary>
        public void Use(Interactable it) { if (it == null || !it.active) return; it.onUse?.Invoke(); onUse?.Invoke(it); }

        /// <summary>Pause looking and walking while a menu (the job board) is open.</summary>
        public bool frozen;
        public void Freeze(bool on) { frozen = on; Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; if (promptRoot) promptRoot.SetActive(!on); if (dot) dot.enabled = !on; }

        void BuildUI()
        {
            var cgo = new GameObject("On-foot UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var c = cgo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 8;
            var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            ui = (RectTransform)cgo.transform;
            dot = UI.Img(ui, new Color(1, 1, 1, .7f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(7, 7), new Vector2(.5f, .5f));
            dot.sprite = Resources.Load<Sprite>("UIArt/diamond");
            var pr = UI.Node(ui, "Prompt", new Vector2(.5f, .5f), new Vector2(0, -88), new Vector2(520, 44), new Vector2(.5f, .5f)); promptRoot = pr.gameObject;
            var plate = UI.Img(pr, new Color(.03f, .035f, .045f, .86f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 44), new Vector2(.5f, .5f));
            plate.sprite = Resources.Load<Sprite>("UIArt/tag_hatch"); plate.type = Image.Type.Sliced; plate.color = new Color(.1f, .12f, .14f, .9f);
            UI.Img(pr, UI.Amber, new Vector2(0, .5f), new Vector2(0, 0), new Vector2(4, 44), new Vector2(0, .5f));
            promptKey = UI.Img(pr, Color.white, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(44, 32), new Vector2(0, .5f));
            promptKey.sprite = Resources.Load<Sprite>("UIArt/keycap"); promptKey.type = Image.Type.Sliced;
            keyText = UI.Txt(promptKey.transform, "E", UI.PxB, 18, UI.Ink, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(44, 32), new Vector2(.5f, .5f));
            promptText = UI.Txt(pr, "", UI.BodyB, 21, UI.Paper, TextAnchor.MiddleLeft, new Vector2(0, .5f), new Vector2(74, 0), new Vector2(430, 40), new Vector2(0, .5f), .04f);
            promptRoot.SetActive(false);
        }

        void PlaceCamera()
        {
            var fwd = Quaternion.Euler(0, yaw, 0);
            var eye = transform.position + Vector3.up * (EyeH + Mathf.Sin(bob * 2) * .035f) + fwd * Vector3.right * Mathf.Cos(bob) * .02f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, Mathf.Cos(bob) * .4f));
            cam.nearClipPlane = .05f; cam.fieldOfView = 74;
        }
        // the dialogue and menus like to drive the camera; on foot it's ours
        void LateUpdate()
        {
            if (ChaseCam.I && ChaseCam.I.enabled) ChaseCam.I.enabled = false;
            // in conversation, turn to face the speaker and hold there
            focusK = Mathf.MoveTowards(focusK, focusOn ? 1 : 0, Time.deltaTime * 2.5f);
            if (focusOn)
            {
                var to = focusOn.position - (transform.position + Vector3.up * EyeH);
                float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, wantPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, wantYaw, 1 - Mathf.Exp(-Time.deltaTime * 5)); pitch = Mathf.Lerp(pitch, wantPitch + 3, 1 - Mathf.Exp(-Time.deltaTime * 5));
            }
            if (!Cinematic) PlaceCamera();
            ChoiceTick();
            MarkTick();
        }

        void Update()
        {
            if (frozen || Cinematic || Time.timeScale == 0 || focusOn) { if (promptRoot) promptRoot.SetActive(false); return; }
            float dt = Time.deltaTime;
            // look
            var look = Controls.Look * 150 * dt + new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.1f;
            yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -80, 80);
            // walk
            var mv = Controls.Move; bool hurry = Input.GetKey(KeyCode.LeftShift) || Controls.Boost;
            var fwd = Quaternion.Euler(0, yaw, 0);
            var v = fwd * new Vector3(mv.x, 0, mv.y) * (hurry ? Run : Walk);
            vy = cc.isGrounded ? -1 : vy + Physics.gravity.y * dt;
            cc.Move((v + Vector3.up * vy) * dt);
            float sp = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            if (sp > .4f && cc.isGrounded)
            {
                bob += dt * sp * 2.15f; stepT -= dt * sp;
                if (stepT <= 0) { stepT = hurry ? 1.55f : 1.25f; var s = steps[UnityEngine.Random.Range(0, steps.Length)]; if (s) foot.PlayOneShot(s, (hurry ? .5f : .34f) * Save.D.volume); }
            }
            else bob = Mathf.Lerp(bob, Mathf.Round(bob / Mathf.PI) * Mathf.PI, dt * 6);
            PlaceCamera();
            // what's in reach
            focus = null;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, Reach, ~(1 << 2), QueryTriggerInteraction.Collide))
                focus = hit.collider.GetComponentInParent<Interactable>();
            if (focus == null) foreach (var it in Interactable.Near) if (it && it.isActiveAndEnabled && it.reach > 0 && Vector3.Distance(it.transform.position, transform.position + Vector3.up) < it.reach) { focus = it; break; }
            if (focus != null && focus.isActiveAndEnabled)
            {
                promptRoot.SetActive(true); promptText.text = focus.prompt.ToUpperInvariant();
                keyText.text = Controls.Family == "ps" ? "□" : Controls.Family == "xbox" ? "X" : "E";
                promptText.color = focus.active ? UI.Paper : UI.Dim; promptKey.color = focus.active ? Color.white : new Color(1, 1, 1, .35f);
                if (focus.active && (Input.GetKeyDown(KeyCode.E) || Controls.PadDown(2))) { Sfx.Play("tick", .4f, 1.1f); focus.onUse?.Invoke(); onUse?.Invoke(focus); }
            }
            else promptRoot.SetActive(false);
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked && !Choosing) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
    }
}
