using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoxNoodle
{
    // ======================= Data =======================
    [Serializable]
    public class SaveData
    {
        public int day = 1, coins, total, pots = 1, tip;
        public float potSpeed = 1f, patience = 1f;
        public bool tea, muted, tutDone;
        public int[] stars = new int[200];
    }

    public class Topping { public string k, name; public int day; public Topping(string k, string n, int d) { this.k = k; name = n; day = d; } }

    public class Customer
    {
        public Art.Species sp; public List<string> tops; public bool tea, teaDone, bowl, leaving, tut;
        public float p, maxP; public string key = "";
    }

    public class Pot { public string st = "idle"; public float p; public Image face, icon, bar; public Text label; public GameObject barRoot; public string key = ""; }

    public class Bowl { public List<string> tops = new List<string>(); }

    // ======================= Game =======================
    /// <summary>
    /// Fox Noodle Bar — Unity edition. Builds its whole UI from code at runtime,
    /// so the project needs no scene setup beyond an empty scene.
    /// </summary>
    public class FoxNoodleGame : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<FoxNoodleGame>() != null) return;
            var go = new GameObject("FoxNoodleGame");
            go.AddComponent<Sfx>();
            go.AddComponent<FoxNoodleGame>();
        }

        static readonly Topping[] TOPS =
        {
            new Topping("egg","Trứng",1), new Topping("fish","Chả cá",1), new Topping("leaf","Hành",2),
            new Topping("pork","Thịt",3), new Topping("shrimp","Tôm",4),
        };
        static readonly string[] YUM = { "Ngon quá!", "Tuyệt vời!", "Đúng ý mình!", "Thơm ghê!", "Mai ghé tiếp!" };
        static readonly string[] TUT = { "Chạm vào nồi để nấu mì", "Đợi mì chín…", "Chạm nồi để lấy mì ra bát", "Thêm topping khách gọi: Trứng", "Chạm vào khách để phục vụ!" };

        SaveData S = new SaveData();

        // day state
        float t, len = 90, spawnT;
        int earned, served, lost, combo, best, sel, tut = -1;
        bool running, paused;
        Customer[] seats = new Customer[3];
        Bowl[] slots = new Bowl[2];
        List<Pot> pots = new List<Pot>();
        Pot teaPot = new Pot();

        // UI refs
        RectTransform canvas, hudRoot, seatsRoot, kitchen, overlay, potsRow, toastRT, fxLayer;
        Text dayText, coinText, comboText, toastText, guideText;
        Image timeFill; Image[] starImgs = new Image[3]; GameObject comboRoot, guideRoot; Image muteIcon;
        RectTransform[] seatRT = new RectTransform[3];
        Image[] slotFace = new Image[2]; RectTransform[] slotRT = new RectTransform[2];
        Dictionary<string, RectTransform> topBtn = new Dictionary<string, RectTransform>();
        RectTransform coinRT; GameObject hintRing; RectTransform hintTarget;

        // ======================= Lifecycle =======================
        void Start()
        {
            Application.targetFrameRate = 60;
            Load();
            Sfx.I.Muted = S.muted;
            BuildScaffold();
            ShowIntro();
        }

        void Load()
        {
            var json = PlayerPrefs.GetString("foxNoodle", "");
            if (!string.IsNullOrEmpty(json)) { try { S = JsonUtility.FromJson<SaveData>(json); } catch { S = new SaveData(); } }
            if (S.stars == null || S.stars.Length < 200) S.stars = new int[200];
        }
        void Save() { PlayerPrefs.SetString("foxNoodle", JsonUtility.ToJson(S)); PlayerPrefs.Save(); }

        void OnApplicationPause(bool p) { if (p && running && !paused) SetPause(true); }

        int Goal() => 40 + S.day * 25;
        int StarsFor(int e) { int g = Goal(); return e >= g * 1.8f ? 3 : e >= g * 1.4f ? 2 : e >= g ? 1 : 0; }
        float Mult() => Mathf.Min(3f, 1f + (combo - 1) * .5f);
        float CookTime() => 3.5f / S.potSpeed;
        static Topping T(string k) => TOPS.First(x => x.k == k);

        // ======================= Scaffold =======================
        void BuildScaffold()
        {
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = 0f;
            canvas = (RectTransform)cgo.transform;
            if (FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (Camera.main == null) { var cam = new GameObject("Camera", typeof(Camera)); cam.tag = "MainCamera"; cam.GetComponent<Camera>().backgroundColor = Art.Kitchen; cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor; }

            // ---- Background layers ----
            var bg = UI.Stretch(canvas, "BG");
            var kbg = UI.Img(bg, "Kitchen", Art.Solid(4), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Art.Kitchen, true);
            Fill(kbg.rectTransform);
            var sky = UI.Img(bg, "Sky", Art.Solid(4), new Vector2(.5f, 1), new Vector2(0, -170), new Vector2(1200, 340), Art.Sky, true);
            for (int i = 0; i < 3; i++) UI.Img(bg, "Cloud", Art.Dot(), new Vector2(.5f, 1), new Vector2(-380 + i * 360, -110 - (i % 2) * 40), new Vector2(170, 60), Color.white);
            var floor = UI.Img(bg, "Floor", Art.Checker(), new Vector2(.5f, 1), new Vector2(0, -620), new Vector2(1080, 560), Color.white);
            floor.type = Image.Type.Tiled; floor.preserveAspect = false; floor.pixelsPerUnitMultiplier = .5f;
            var counter = UI.Img(bg, "Counter", Art.Solid(4), new Vector2(.5f, 1), new Vector2(0, -930), new Vector2(1100, 64), Art.Mint, true);
            UI.Img(counter.transform, "Edge", Art.Solid(4), new Vector2(.5f, 1), new Vector2(0, 0), new Vector2(1100, 8), Art.Ink, true);
            UI.Img(counter.transform, "Edge2", Art.Solid(4), new Vector2(.5f, 0), new Vector2(0, 0), new Vector2(1100, 8), Art.Ink, true);
            for (int i = 0; i < 18; i++) UI.Img(counter.transform, "dot", Art.Dot(), new Vector2(0, .5f), new Vector2(30 + i * 62, 0), new Vector2(18, 18), new Color(1, 1, 1, .6f));

            // ---- Stall (awning, noren, lanterns) ----
            var awn = UI.Card(canvas, "Awning", new Vector2(.5f, 1), new Vector2(0, -240), new Vector2(1040, 110), Color.white, 36, 8);
            var stripes = UI.Img(awn.transform, "Stripes", Art.Stripes(), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1010, 82), Color.white);
            stripes.type = Image.Type.Tiled; stripes.preserveAspect = false; stripes.pixelsPerUnitMultiplier = .58f;
            var scal = UI.Img(canvas, "Scallop", Art.Scallop(), new Vector2(.5f, 1), new Vector2(0, -312), new Vector2(1040, 40), Color.white);
            scal.type = Image.Type.Tiled; scal.preserveAspect = false; scal.pixelsPerUnitMultiplier = .65f;
            string[] noren = { "MÌ", "CÁO", "NGON" };
            for (int i = 0; i < 3; i++)
            {
                var n = UI.Card(canvas, "Noren", new Vector2(.5f, 1), new Vector2(-250 + i * 250, -370), new Vector2(220, 90), i == 1 ? (Color)Art.Mint : (Color)Art.Cream, 18, 0);
                UI.Label(n.transform, noren[i], 44, Art.Coral, new Vector2(.5f, .5f), Vector2.zero, new Vector2(220, 90));
                StartCoroutine(Sway(n.transform.parent, i * .7f));
            }
            for (int i = 0; i < 2; i++)
            {
                var l = UI.Img(canvas, "Lantern", Art.Lantern(), new Vector2(i, 1), new Vector2(i == 0 ? 70 : -70, -360), new Vector2(84, 116));
                StartCoroutine(Sway(l.transform, i * 1.1f));
            }

            // ---- HUD ----
            hudRoot = UI.Rect(canvas, "HUD", new Vector2(.5f, 1), new Vector2(0, -90), new Vector2(1060, 110));
            var dayCard = UI.Card(hudRoot, "Day", new Vector2(0, .5f), new Vector2(130, 0), new Vector2(240, 96), Art.Orange, 26, 8);
            dayText = UI.Label(dayCard.transform, "Ngày 1", 44, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 96));
            AddOutline(dayText);
            var bar = UI.Card(hudRoot, "TimeBar", new Vector2(.5f, .5f), new Vector2(-70, 0), new Vector2(300, 44), Art.Cream, 20, 0);
            timeFill = UI.Img(bar.transform, "Fill", Art.Solid(14), new Vector2(0, .5f), new Vector2(0, 0), new Vector2(280, 28), Art.Gold, true);
            timeFill.rectTransform.pivot = new Vector2(0, .5f); timeFill.rectTransform.anchoredPosition = new Vector2(10, 0);
            var coinCard = UI.Card(hudRoot, "Coins", new Vector2(1, .5f), new Vector2(-320, 0), new Vector2(230, 90), Art.Cream, 26, 8);
            coinRT = (RectTransform)coinCard.transform.parent;
            UI.Img(coinCard.transform, "Coin", Art.Coin(), new Vector2(0, .5f), new Vector2(45, 0), new Vector2(56, 56));
            coinText = UI.Label(coinCard.transform, "0", 38, Art.Ink, new Vector2(.5f, .5f), new Vector2(28, 0), new Vector2(160, 80));
            var mute = UI.Button(hudRoot, "Mute", new Vector2(1, .5f), new Vector2(-150, 0), new Vector2(90, 90), Art.Cream, ToggleMute, 24);
            muteIcon = UI.Img(mute.transform, "Icon", Art.Dot(), new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34), S.muted ? (Color)Art.Danger : (Color)Art.Mint);
            UI.Label(mute.transform, "♪", 46, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(90, 90));
            var pause = UI.Button(hudRoot, "Pause", new Vector2(1, .5f), new Vector2(-45, 0), new Vector2(90, 90), Art.Cream, () => SetPause(true), 24);
            UI.Label(pause.transform, "II", 40, Art.Orange, new Vector2(.5f, .5f), Vector2.zero, new Vector2(90, 90));
            var starsRow = UI.Rect(canvas, "Stars", new Vector2(.5f, 1), new Vector2(0, -205), new Vector2(240, 70));
            for (int i = 0; i < 3; i++) starImgs[i] = UI.Img(starsRow, "Star", Art.Star(false), new Vector2(.5f, .5f), new Vector2(-70 + i * 70, 0), new Vector2(62, 62));
            var cb = UI.Card(canvas, "Combo", new Vector2(0, 1), new Vector2(160, -450), new Vector2(260, 70), Art.Coral, 22, 6);
            comboRoot = cb.transform.parent.gameObject; comboRoot.transform.localRotation = Quaternion.Euler(0, 0, 6);
            comboText = UI.Label(cb.transform, "Combo ×1.5", 36, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(260, 70));
            AddOutline(comboText); comboRoot.SetActive(false);

            // ---- Seats ----
            seatsRoot = UI.Rect(canvas, "Seats", new Vector2(.5f, 1), new Vector2(0, -680), new Vector2(1080, 480));
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var s = UI.Rect(seatsRoot, "Seat" + i, new Vector2(.5f, .5f), new Vector2(-340 + i * 340, 0), new Vector2(320, 480));
                var hit = s.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
                var pr = s.gameObject.AddComponent<Pressable>(); pr.onPress = () => Serve(idx);
                seatRT[i] = s;
            }

            // ---- Kitchen (bottom anchored) ----
            kitchen = UI.Rect(canvas, "Kitchen", new Vector2(.5f, 0), new Vector2(0, 470), new Vector2(1080, 940));
            potsRow = UI.Rect(kitchen, "Pots", new Vector2(.5f, .5f), new Vector2(0, 330), new Vector2(1080, 200));
            var slotsRow = UI.Rect(kitchen, "Slots", new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(1080, 260));
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                slotFace[i] = UI.Button(slotsRow, "Slot" + i, new Vector2(.5f, .5f), new Vector2(-190 + i * 380, 0), new Vector2(340, 230), Art.Pink, () => { sel = idx; Sfx.I.Tap(); RenderSlots(); }, 40);
                slotRT[i] = (RectTransform)slotFace[i].transform.parent;
            }
            var shelf = UI.Card(kitchen, "Shelf", new Vector2(.5f, .5f), new Vector2(0, -180), new Vector2(1020, 220), Art.Wood, 36, 10);
            for (int i = 0; i < TOPS.Length; i++)
            {
                var tp = TOPS[i];
                var b = UI.Button(shelf.transform, "Top_" + tp.k, new Vector2(.5f, .5f), new Vector2(-380 + i * 190, 18), new Vector2(160, 150), Art.Cream, () => AddTop(tp.k), 30);
                var ic = UI.Img(b.transform, "Icon", Art.Topping(tp.k), new Vector2(.5f, .5f), new Vector2(0, 8), new Vector2(104, 104));
                var tag = UI.Card(b.transform.parent, "Tag", new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(150, 44), Art.Cream, 14, 0);
                UI.Label(tag.transform, tp.name, 28, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 44));
                topBtn[tp.k] = (RectTransform)b.transform.parent;
            }
            var chef = UI.Img(canvas, "Chef", Art.FoxChef(), new Vector2(1, 0), new Vector2(-85, 100), new Vector2(150, 195));
            StartCoroutine(Bob(chef.rectTransform, 0));

            var g = UI.Card(canvas, "Guide", new Vector2(.5f, 0), new Vector2(-80, 70), new Vector2(760, 90), Color.white, 26, 8);
            guideRoot = g.transform.parent.gameObject;
            guideText = UI.Label(g.transform, "", 36, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(740, 90));
            guideRoot.SetActive(false);

            fxLayer = UI.Stretch(canvas, "FX");
            var tst = UI.Card(canvas, "Toast", new Vector2(.5f, 1), new Vector2(0, -470), new Vector2(760, 80), Art.Ink, 24, 0);
            toastRT = (RectTransform)tst.transform.parent;
            toastText = UI.Label(tst.transform, "", 34, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(740, 80));
            toastRT.gameObject.SetActive(false);

            overlay = UI.Stretch(canvas, "Overlay");
            var ov = overlay.gameObject.AddComponent<Image>(); ov.color = new Color(1f, .91f, .77f, .96f);
        }

        static void Fill(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        static void AddOutline(Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Art.Ink; o.effectDistance = new Vector2(2, -3); }

        // ======================= Day =======================
        void NewDay()
        {
            t = 0; earned = served = lost = combo = best = 0; sel = 0; spawnT = 1.2f; running = true; paused = false;
            seats = new Customer[3]; slots = new Bowl[2];
            tut = (S.day == 1 && !S.tutDone) ? 0 : -1;
            BuildPots(); BuildToppingLocks();
            foreach (var r in seatRT) Clear(r);
            RenderSlots(); RenderHud();
            if (tut == 0) { seats[1] = MkCust(new List<string> { "egg" }, false); seats[1].tut = true; Guide(); }
        }

        void BuildPots()
        {
            Clear(potsRow); pots.Clear();
            int n = S.pots + (S.tea ? 1 : 0) + 1; float w = 230, gap = 30, x0 = -(n * w + (n - 1) * gap) / 2 + w / 2; int k = 0;
            for (int i = 0; i < S.pots; i++)
            {
                var p = new Pot(); int idx = i;
                p.face = UI.Button(potsRow, "Pot" + i, new Vector2(.5f, .5f), new Vector2(x0 + k++ * (w + gap), 0), new Vector2(w, 180), Art.Cream, () => ClickPot(idx), 34);
                MakePotUI(p); pots.Add(p);
            }
            if (S.tea)
            {
                teaPot = new Pot();
                teaPot.face = UI.Button(potsRow, "Tea", new Vector2(.5f, .5f), new Vector2(x0 + k++ * (w + gap), 0), new Vector2(w, 180), Art.Cream, ClickTea, 34);
                MakePotUI(teaPot);
            }
            var trash = UI.Button(potsRow, "Trash", new Vector2(.5f, .5f), new Vector2(x0 + k * (w + gap), 0), new Vector2(w, 180), Art.Cream, () =>
            { if (slots[sel] != null) { slots[sel] = null; Sfx.I.Tap(); RenderSlots(); } }, 34);
            UI.Img(trash.transform, "Icon", Art.Trash(), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(110, 120));
            Tag(trash.transform.parent, "Bỏ bát");
        }
        void MakePotUI(Pot p)
        {
            p.icon = UI.Img(p.face.transform, "Icon", Art.Pot("idle"), new Vector2(.5f, .5f), new Vector2(0, 14), new Vector2(150, 128));
            p.barRoot = UI.Card(p.face.transform, "Bar", new Vector2(.5f, 0), new Vector2(0, 28), new Vector2(180, 26), Color.white, 12, 0).transform.parent.gameObject;
            p.bar = UI.Img(p.barRoot.transform.GetChild(1), "Fill", Art.Solid(8), new Vector2(0, .5f), new Vector2(6, 0), new Vector2(168, 14), Art.Gold, true);
            p.bar.rectTransform.pivot = new Vector2(0, .5f);
            p.label = Tag(p.face.transform.parent, "Nấu mì");
        }
        Text Tag(Transform parent, string s)
        {
            var tag = UI.Card(parent, "Tag", new Vector2(.5f, 0), new Vector2(0, -14), new Vector2(200, 48), Art.Cream, 14, 0);
            return UI.Label(tag.transform, s, 30, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 48));
        }
        void BuildToppingLocks()
        {
            foreach (var tp in TOPS)
            {
                var rt = topBtn[tp.k]; bool locked = tp.day > S.day;
                var lk = rt.Find("Lock"); if (lk) Kill(lk);
                rt.GetComponent<Pressable>().interactable = !locked;
                foreach (var img in rt.GetComponentsInChildren<Image>()) if (img.name == "Icon") img.color = locked ? new Color(.6f, .55f, .5f, .6f) : Color.white;
                rt.GetComponentInChildren<Text>().text = locked ? "Ngày " + tp.day : tp.name;
                if (locked) UI.Img(rt, "Lock", Art.Lock(), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(64, 64));
            }
        }
        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Kill(t.GetChild(i)); }
        static void Kill(Transform c) { c.name = "_dead"; c.gameObject.SetActive(false); Destroy(c.gameObject); }

        // ======================= Actions =======================
        void ClickPot(int i)
        {
            if (!running || paused) return;
            var p = pots[i];
            if (p.st == "idle") { p.st = "cook"; p.p = 0; Sfx.I.Tap(); if (tut == 0) { tut = 1; Guide(); } }
            else if (p.st == "ready")
            {
                int f = slots[sel] == null ? sel : Array.IndexOf(slots, null);
                if (f < 0) { StartCoroutine(Shake(p.face.transform.parent)); Sfx.I.Wrong(); Toast("Khay đầy! Bỏ bớt bát"); return; }
                slots[f] = new Bowl(); sel = f; p.st = "idle"; Sfx.I.Tap(); RenderSlots(); StartCoroutine(Pop(slotRT[f]));
                if (tut == 2) { tut = 3; Guide(); }
            }
            else if (p.st == "burn") { p.st = "idle"; Sfx.I.Tap(); }
        }
        void ClickTea() { if (!running || paused) return; if (teaPot.st == "idle") { teaPot.st = "cook"; teaPot.p = 0; Sfx.I.Tap(); } }

        void AddTop(string k)
        {
            if (!running || paused) return;
            if (slots[sel] == null)
            {
                int o = Array.FindIndex(slots, b => b != null);
                if (o < 0) { Toast("Chưa có bát mì — nấu mì trước!"); Sfx.I.Wrong(); return; }
                sel = o;
            }
            var bw = slots[sel]; if (bw.tops.Contains(k)) { Sfx.I.Tap(); return; }
            bw.tops.Add(k); Sfx.I.Tap(); RenderSlots(); StartCoroutine(Pop(slotRT[sel]));
            if (tut == 3) { var c = seats.FirstOrDefault(x => x != null); if (c != null && c.tops.All(bw.tops.Contains)) { tut = 4; Guide(); } }
        }

        static bool Matches(Bowl b, Customer c) => b != null && b.tops.Count == c.tops.Count && c.tops.All(b.tops.Contains);

        void Serve(int i)
        {
            if (!running || paused) return;
            var c = seats[i]; if (c == null || c.leaving) return;
            if (c.tea && !c.teaDone && S.tea && teaPot.st == "ready") { c.teaDone = true; teaPot.st = "idle"; Sfx.I.Tap(); }
            else if (!c.bowl)
            {
                int idx = Matches(slots[sel], c) ? sel : Array.FindIndex(slots, b => Matches(b, c));
                if (idx < 0)
                {
                    var b = slots[sel] ?? slots.FirstOrDefault(x => x != null);
                    string why = "Chưa có bát mì!";
                    if (b != null)
                    {
                        var miss = c.tops.Where(x => !b.tops.Contains(x)).Select(x => T(x).name).ToArray();
                        var extra = b.tops.Where(x => !c.tops.Contains(x)).Select(x => T(x).name).ToArray();
                        why = (miss.Length > 0 ? "Thiếu " + string.Join(", ", miss) : "") + (miss.Length > 0 && extra.Length > 0 ? " · " : "") + (extra.Length > 0 ? "Thừa " + string.Join(", ", extra) : "");
                    }
                    Sfx.I.Wrong(); BreakCombo(); StartCoroutine(Shake(seatRT[i])); Float(seatRT[i], why, Art.Danger, 30); return;
                }
                c.bowl = true; slots[idx] = null; RenderSlots();
            }
            else return;
            c.key = "";
            if (c.bowl && (!c.tea || c.teaDone))
            {
                combo++; best = Mathf.Max(best, combo);
                float m = Mult();
                int baseP = 6 + c.tops.Count * 3 + (c.tea ? 4 : 0) + Mathf.RoundToInt(c.p / c.maxP * 5) + S.tip;
                int pay = Mathf.RoundToInt(baseP * m);
                earned += pay; S.coins += pay; S.total += pay; served++;
                Sfx.I.Coin(combo);
                Float(seatRT[i], "+" + pay + (m > 1 ? "  ×" + m : ""), Art.Hex("FFD23E"), 54);
                Float(seatRT[i], YUM[UnityEngine.Random.Range(0, YUM.Length)], Art.Ink, 30, 140);
                StartCoroutine(FlyCoins(seatRT[i]));
                c.leaving = true; StartCoroutine(Leave(i, c));
                if (tut == 4) { tut = -1; S.tutDone = true; Save(); Guide(); Toast("Tuyệt! Giờ quán mở cửa thật!"); }
                RenderHud();
            }
        }
        IEnumerator Leave(int i, Customer c)
        {
            var a = seatRT[i].Find("Animal");
            float k = 0;
            while (k < 1 && a != null) { k += Time.deltaTime / .6f; a.localPosition = new Vector3(0, Mathf.Sin(k * Mathf.PI) * 30 - k * 40, 0); a.GetComponent<Image>().color = new Color(1, 1, 1, 1 - k); yield return null; }
            if (seats[i] == c) { seats[i] = null; Clear(seatRT[i]); }
        }
        void BreakCombo() { if (combo > 1) Toast("Mất combo ×" + Mult()); combo = 0; RenderHud(); }

        Customer MkCust(List<string> tops, bool tea)
        {
            float maxP = (28 - Mathf.Min(S.day, 8)) * S.patience;
            return new Customer { sp = Art.Animals[UnityEngine.Random.Range(0, Art.Animals.Length)], tops = tops, tea = tea, p = maxP, maxP = maxP };
        }
        void Spawn()
        {
            var free = Enumerable.Range(0, 3).Where(i => seats[i] == null).ToList(); if (free.Count == 0) return;
            var avail = TOPS.Where(x => x.day <= S.day).ToList();
            int n = Mathf.Min(avail.Count, 1 + Mathf.FloorToInt(UnityEngine.Random.value * Mathf.Min(3f, 1 + S.day / 2f)));
            var tops = avail.OrderBy(_ => UnityEngine.Random.value).Take(n).Select(x => x.k).ToList();
            seats[free[UnityEngine.Random.Range(0, free.Count)]] = MkCust(tops, S.tea && UnityEngine.Random.value < .45f);
        }

        // ======================= Loop =======================
        void Update()
        {
            if (!running || paused) return;
            float dt = Mathf.Min(.1f, Time.deltaTime);
            bool tutOn = tut >= 0;
            if (!tutOn) t += dt;
            foreach (var p in pots.Concat(S.tea ? new[] { teaPot } : new Pot[0]))
            {
                bool isTea = p == teaPot;
                if (p.st == "cook") { p.p += dt / (isTea ? 2.5f : CookTime()); if (p.p >= 1) { p.st = "ready"; p.p = 0; Sfx.I.Ready(); StartCoroutine(Pop(p.face.transform.parent)); if (tut == 1) { tut = 2; Guide(); } } }
                else if (p.st == "ready" && !isTea && !tutOn) { p.p += dt / 6f; if (p.p >= 1) { p.st = "burn"; Sfx.I.Burn(); Toast("Mì cháy rồi!"); } }
            }
            if (!tutOn) { spawnT -= dt; if (spawnT <= 0 && t < len) { Spawn(); spawnT = Mathf.Max(2.5f, 7 - S.day * .5f) + UnityEngine.Random.value * 3; } }
            for (int i = 0; i < 3; i++)
            {
                var c = seats[i];
                if (c != null && !c.leaving && !c.tut)
                {
                    c.p -= dt;
                    if (c.p <= 0) { seats[i] = null; lost++; Sfx.I.Leave(); BreakCombo(); Float(seatRT[i], "Hừ! Đợi lâu quá", Art.Danger, 32); Clear(seatRT[i]); }
                }
            }
            if (t >= len && seats.All(s => s == null)) EndDay();
            Render();
        }

        // ======================= Render =======================
        void RenderHud()
        {
            dayText.text = "Ngày " + S.day;
            coinText.text = earned + "<size=24>/" + Goal() + "</size>";
            coinText.supportRichText = true;
            int st = StarsFor(earned);
            for (int i = 0; i < 3; i++) starImgs[i].sprite = Art.Star(st > i);
            comboRoot.SetActive(combo > 1);
            comboText.text = "Combo ×" + Mult();
            if (muteIcon) muteIcon.color = S.muted ? (Color)Art.Danger : (Color)Art.Mint;
        }

        void Render()
        {
            timeFill.rectTransform.sizeDelta = new Vector2(280 * Mathf.Clamp01(1 - t / len), 28);
            foreach (var p in pots) RenderPot(p, false);
            if (S.tea) RenderPot(teaPot, true);
            for (int i = 0; i < 3; i++) RenderSeat(i);
        }

        void RenderPot(Pot p, bool tea)
        {
            bool warn = !tea && p.st == "ready" && p.p > .6f;
            string key = p.st + warn;
            if (p.key != key)
            {
                p.key = key;
                p.icon.sprite = tea ? Art.Kettle(p.st == "ready") : Art.Pot(p.st);
                p.label.text = tea ? (p.st == "idle" ? "Pha trà" : p.st == "cook" ? "Đang pha…" : "Trà xong")
                    : p.st == "idle" ? "Nấu mì" : p.st == "cook" ? "Đang nấu…" : p.st == "ready" ? (warn ? "Sắp cháy!" : "Lấy mì!") : "Cháy! Dọn";
                p.face.color = p.st == "ready" ? (warn ? (Color)Art.Hex("FFB877") : (Color)Art.Mint) : p.st == "burn" ? (Color)Art.Coral : (Color)Art.Cream;
                p.barRoot.SetActive(p.st == "cook" || (p.st == "ready" && !tea));
            }
            if (p.barRoot.activeSelf)
            {
                float f = p.st == "ready" ? 1 - p.p : p.p;
                p.bar.rectTransform.sizeDelta = new Vector2(168 * Mathf.Clamp01(f), 14);
                p.bar.color = p.st == "ready" ? (warn ? (Color)Art.Danger : (Color)Art.Mint) : (Color)Art.Gold;
            }
            if (warn) p.face.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 50) * 3, p.face.transform.localPosition.y, 0);
        }

        Art.Mood MoodOf(Customer c) => c.leaving || c.bowl || c.teaDone ? Art.Mood.Happy : c.p / c.maxP > .5f ? Art.Mood.Calm : c.p / c.maxP > .25f ? Art.Mood.Neutral : Art.Mood.Angry;

        void RenderSeat(int i)
        {
            var c = seats[i]; var rt = seatRT[i];
            if (c == null)
            {
                if (rt.Find("Stool") == null) { Clear(rt); UI.Img(rt, "Stool", Art.Stool(), new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(150, 140)); }
                return;
            }
            if (c.leaving) return;
            string key = c.sp.Key + MoodOf(c) + c.bowl + c.teaDone;
            if (c.key != key)
            {
                c.key = key; Clear(rt);
                // order bubble
                int items = c.tops.Count + 1 + (c.tea ? 1 : 0);
                float bw = 40 + items * 72;
                var bub = UI.Card(rt, "Bubble", new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(bw, 100), Color.white, 26, 6);
                float x = -bw / 2 + 56;
                var bowlIc = UI.Img(bub.transform, "Bowl", Art.Bowl(true), new Vector2(.5f, .5f), new Vector2(x, 0), new Vector2(70, 50), c.bowl ? new Color(1, 1, 1, .25f) : Color.white); x += 72;
                foreach (var k in c.tops) { UI.Img(bub.transform, "T", Art.Topping(k), new Vector2(.5f, .5f), new Vector2(x, 0), new Vector2(62, 62), c.bowl ? new Color(1, 1, 1, .25f) : Color.white); x += 72; }
                if (c.tea) UI.Img(bub.transform, "Tea", Art.Topping("tea"), new Vector2(.5f, .5f), new Vector2(x, 0), new Vector2(62, 62), c.teaDone ? new Color(1, 1, 1, .25f) : Color.white);
                var an = UI.Img(rt, "Animal", Art.Animal(c.sp, MoodOf(c)), new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(200, 220));
                StartCoroutine(Bob(an.rectTransform, i * .6f));
                var nm = UI.Card(rt, "Name", new Vector2(.5f, 0), new Vector2(0, 62), new Vector2(180, 44), Art.Cream, 14, 0);
                UI.Label(nm.transform, c.sp.Name, 28, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(180, 44));
                var pat = UI.Card(rt, "Pat", new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(220, 30), Art.Cream, 14, 0);
                var fill = UI.Img(pat.transform, "Fill", Art.Solid(8), new Vector2(0, .5f), new Vector2(6, 0), new Vector2(208, 18), Art.Mint, true);
                fill.rectTransform.pivot = new Vector2(0, .5f); fill.name = "PatFill";
                if (c.tut) { /* hint ring follows guide */ }
            }
            var pf = rt.Find("Pat/Face/PatFill");
            if (pf != null)
            {
                float r = Mathf.Clamp01(c.p / c.maxP);
                var img = pf.GetComponent<Image>(); img.rectTransform.sizeDelta = new Vector2(208 * r, 18);
                img.color = r > .5f ? (Color)Art.Mint : r > .25f ? (Color)Art.Hex("FFC94A") : (Color)Art.Danger;
            }
        }

        void RenderSlots()
        {
            for (int i = 0; i < 2; i++)
            {
                var face = slotFace[i]; var s = slots[i];
                face.color = i == sel ? (Color)Art.Gold : (Color)Art.Pink;
                for (int k = face.transform.childCount - 1; k >= 0; k--) Kill(face.transform.GetChild(k));
                UI.Img(face.transform, "Bowl", Art.Bowl(s != null), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(220, 154));
                if (s != null)
                {
                    float x = -(s.tops.Count - 1) * 30;
                    foreach (var k in s.tops) { UI.Img(face.transform, "T", Art.Topping(k), new Vector2(.5f, .5f), new Vector2(x, 40), new Vector2(64, 64)); x += 60; }
                }
                var tagParent = slotRT[i]; var old = tagParent.Find("Tag"); if (old) Kill(old);
                Tag(tagParent, s != null ? "Bát " + (i + 1) : "Khay trống");
            }
        }

        // ======================= Tutorial =======================
        void Guide()
        {
            if (hintRing) Destroy(hintRing);
            if (tut < 0) { guideRoot.SetActive(false); return; }
            guideRoot.SetActive(true); guideText.text = TUT[tut];
            RectTransform target = tut == 0 || tut == 2 ? (RectTransform)pots[0].face.transform.parent : tut == 3 ? topBtn["egg"] : tut == 4 ? seatRT[1] : null;
            if (target == null) return;
            var ring = UI.Img(target, "Hint", Art.Panel(36, 8), new Vector2(.5f, .5f), Vector2.zero, target.sizeDelta + new Vector2(30, 30), Art.Gold, true);
            ring.transform.SetAsFirstSibling();
            var arrow = UI.Label(ring.transform, "▼", 70, Art.Orange, new Vector2(.5f, 1), new Vector2(0, 50), new Vector2(100, 100));
            AddOutline(arrow);
            hintRing = ring.gameObject;
            StartCoroutine(Pulse(ring.rectTransform));
        }

        // ======================= Juice =======================
        IEnumerator Pop(Transform tr)
        {
            float k = 0; while (k < 1 && tr) { k += Time.deltaTime / .25f; float s = 1 + Mathf.Sin(k * Mathf.PI) * .12f; tr.localScale = new Vector3(s, s, 1); yield return null; }
            if (tr) tr.localScale = Vector3.one;
        }
        IEnumerator Shake(Transform tr)
        {
            var o = tr.localPosition; float k = 0;
            while (k < 1 && tr) { k += Time.deltaTime / .3f; tr.localPosition = o + new Vector3(Mathf.Sin(k * 40) * 12 * (1 - k), 0, 0); yield return null; }
            if (tr) tr.localPosition = o;
        }
        IEnumerator Bob(RectTransform tr, float phase)
        {
            var o = tr.anchoredPosition;
            while (tr) { tr.anchoredPosition = o + new Vector2(0, Mathf.Sin((Time.time + phase) * 2.8f) * 5); yield return null; }
        }
        IEnumerator Sway(Transform tr, float phase)
        {
            while (tr) { tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((Time.time + phase) * 1.6f) * 2f); yield return null; }
        }
        IEnumerator Pulse(RectTransform tr)
        {
            while (tr) { float s = 1 + Mathf.Sin(Time.time * 6) * .04f; tr.localScale = new Vector3(s, s, 1); yield return null; }
        }

        void Float(RectTransform seat, string text, Color col, int size, float y0 = 220)
        {
            var rt = UI.Rect(fxLayer, "Float", new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 80));
            rt.position = seat.position; rt.anchoredPosition += new Vector2(0, y0 - 100);
            var t = UI.Label(rt, text, size, col, new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 80));
            if (col != (Color)Art.Ink) AddOutline(t);
            StartCoroutine(FloatUp(rt, t));
        }
        IEnumerator FloatUp(RectTransform rt, Text t)
        {
            float k = 0; var o = rt.anchoredPosition; var c = t.color;
            while (k < 1) { k += Time.deltaTime / 1.2f; rt.anchoredPosition = o + new Vector2(0, k * 90); t.color = new Color(c.r, c.g, c.b, 1 - k * k); yield return null; }
            Destroy(rt.gameObject);
        }
        IEnumerator FlyCoins(RectTransform from)
        {
            for (int n = 0; n < 5; n++) { StartCoroutine(FlyOne(from.position, coinRT.position)); yield return new WaitForSeconds(.06f); }
        }
        IEnumerator FlyOne(Vector3 a, Vector3 b)
        {
            var img = UI.Img(fxLayer, "Coin", Art.Coin(), new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 60));
            float k = 0; a += new Vector3(UnityEngine.Random.Range(-30f, 30f), 0, 0);
            var mid = (a + b) / 2 + new Vector3(0, 200 * canvas.lossyScale.y, 0);
            while (k < 1) { k += Time.deltaTime / .55f; var p1 = Vector3.Lerp(a, mid, k); var p2 = Vector3.Lerp(mid, b, k); img.transform.position = Vector3.Lerp(p1, p2, k); img.transform.localScale = Vector3.one * (1 - k * .4f); yield return null; }
            Destroy(img.gameObject); StartCoroutine(Pop(coinRT));
        }
        Coroutine toastCo;
        void Toast(string s)
        {
            toastText.text = s; toastRT.gameObject.SetActive(true);
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(HideToast());
        }
        IEnumerator HideToast() { yield return new WaitForSeconds(1.6f); toastRT.gameObject.SetActive(false); }

        // ======================= Menus =======================
        void ToggleMute() { S.muted = !S.muted; Sfx.I.Muted = S.muted; Save(); Sfx.I.Tap(); RenderHud(); }

        void ClearOverlay() { overlay.gameObject.SetActive(true); overlay.SetAsLastSibling(); Clear(overlay); }

        Image BigButton(string text, float y, Action a, bool ghost = false)
        {
            var b = UI.Button(overlay, "Btn", new Vector2(.5f, .5f), new Vector2(0, y), ghost ? new Vector2(520, 100) : new Vector2(600, 140), ghost ? (Color)Art.Cream : (Color)Art.Orange, () => { Sfx.I.Tap(); a(); }, 40);
            var t = UI.Label(b.transform, text, ghost ? 36 : 54, ghost ? (Color)Art.Ink : Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(600, 140));
            if (!ghost) AddOutline(t);
            return b;
        }
        void Title(string s, float y)
        {
            var c = UI.Card(overlay, "Title", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(760, 140), Art.Orange, 40, 12);
            var t = UI.Label(c.transform, s, 70, Color.white, new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 140)); AddOutline(t);
        }

        void ShowIntro()
        {
            running = false; ClearOverlay();
            var chef = UI.Img(overlay, "Chef", Art.FoxChef(), new Vector2(.5f, .5f), new Vector2(0, 430), new Vector2(320, 416));
            StartCoroutine(Bob(chef.rectTransform, 0));
            Title("Fox Noodle Bar", 140);
            int tot = S.stars.Sum();
            var sub = UI.Card(overlay, "Sub", new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(720, 90), Color.white, 30, 8);
            UI.Label(sub.transform, "Quán mì nhỏ của cáo giữa rừng" + (tot > 0 ? "  ·  " + tot + "★" : ""), 36, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(700, 90), TextAnchor.MiddleCenter, false);
            BigButton(S.day > 1 ? "Tiếp tục ngày " + S.day : "Mở quán ▶", -180, () => { overlay.gameObject.SetActive(false); NewDay(); });
            if (S.day > 1 || S.tutDone) BigButton("Chơi lại từ đầu", -340, () => { PlayerPrefs.DeleteKey("foxNoodle"); S = new SaveData(); Sfx.I.Muted = false; ShowIntro(); }, true);
            UI.Label(overlay, "Unity edition · v2.0", 26, Art.Ink, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(800, 40), TextAnchor.MiddleCenter, false);
        }

        void SetPause(bool v)
        {
            if (!running) return;
            paused = v;
            if (!v) { overlay.gameObject.SetActive(false); return; }
            ClearOverlay(); Title("Tạm dừng", 260);
            BigButton("Chơi tiếp ▶", 40, () => SetPause(false));
            BigButton("Về màn hình chính", -120, () => { running = false; paused = false; ShowIntro(); }, true);
        }

        class Upg { public string n, s; public Func<int> c; public Func<bool> can; public Action a; }
        Upg[] UPG => new[]
        {
            new Upg{n="Bếp lửa mạnh",s="Nấu nhanh hơn 30%",c=()=>30+Mathf.RoundToInt(S.potSpeed*40),can=()=>S.potSpeed<2.2f,a=()=>S.potSpeed=Mathf.Round((S.potSpeed+.3f)*10)/10}},
            new Upg{n="Thêm nồi mì",s="Nấu song song",c=()=>80*S.pots,can=()=>S.pots<3,a=()=>S.pots++},
            new Upg{n="Trang trí",s="Khách kiên nhẫn +20%",c=()=>Mathf.RoundToInt(50*S.patience),can=()=>S.patience<1.8f,a=()=>S.patience=Mathf.Round((S.patience+.2f)*10)/10}},
            new Upg{n="Máy pha trà",s="Món mới, +4 xu/món",c=()=>60,can=()=>!S.tea,a=()=>S.tea=true},
            new Upg{n="Nhạc nền",s="+1 xu tip mỗi khách",c=()=>40+S.tip*30,can=()=>S.tip<5,a=()=>S.tip++},
        };

        void EndDay()
        {
            running = false;
            int st = StarsFor(earned), d = S.day; bool ok = st > 0;
            S.stars[Mathf.Min(d, 199)] = Mathf.Max(S.stars[Mathf.Min(d, 199)], st);
            if (ok) S.day++;
            Save(); Sfx.I.Fanfare();
            ShowShop(ok, st, d);
        }

        void ShowShop(bool ok, int st, int d)
        {
            ClearOverlay();
            Title(ok ? "Hết ngày " + d + "!" : "Chưa đạt mục tiêu", 760);
            for (int i = 0; i < 3; i++)
            {
                var s = UI.Img(overlay, "Star", Art.Star(st > i), new Vector2(.5f, .5f), new Vector2(-150 + i * 150, 590), new Vector2(140, 140));
                StartCoroutine(StarIn(s.transform, i * .25f));
            }
            string[] lab = { "xu kiếm được", "khách vui", "khách bỏ đi", "combo cao nhất" };
            string[] val = { earned.ToString(), served.ToString(), lost.ToString(), "×" + Mathf.Min(3f, 1f + (Mathf.Max(1, best) - 1) * .5f) };
            for (int i = 0; i < 4; i++)
            {
                var c = UI.Card(overlay, "Stat", new Vector2(.5f, .5f), new Vector2(-345 + i * 230, 410), new Vector2(210, 150), Color.white, 26, 8);
                UI.Label(c.transform, val[i], 54, Art.Ink, new Vector2(.5f, .5f), new Vector2(0, 22), new Vector2(200, 70));
                UI.Label(c.transform, lab[i], 24, Art.Ink, new Vector2(.5f, .5f), new Vector2(0, -38), new Vector2(200, 40), TextAnchor.MiddleCenter, false);
            }
            var wallet = UI.Card(overlay, "Wallet", new Vector2(.5f, .5f), new Vector2(0, 270), new Vector2(ok ? 360 : 860, 80), Color.white, 24, 6);
            UI.Label(wallet.transform, (ok ? "" : "Cần " + Goal() + " xu cho 1★ — thử lại nhé!  ") + "Ví: " + S.coins, 32, Art.Ink, new Vector2(.5f, .5f), Vector2.zero, new Vector2(840, 80));
            var ups = UPG;
            for (int i = 0; i < ups.Length; i++)
            {
                var u = ups[i]; bool can = u.can(), afford = can && S.coins >= u.c();
                var pos = new Vector2(i % 2 == 0 ? -230 : 230, 110 - (i / 2) * 200);
                var b = UI.Button(overlay, "Upg", new Vector2(.5f, .5f), pos, new Vector2(430, 170), afford ? (Color)Art.Cream : new Color(.9f, .85f, .78f), () =>
                {
                    if (!u.can() || S.coins < u.c()) { Sfx.I.Wrong(); return; }
                    S.coins -= u.c(); u.a(); Sfx.I.Coin(2); Save(); ShowShop(ok, st, d);
                }, 30);
                UI.Label(b.transform, u.n, 36, Art.Ink, new Vector2(.5f, .5f), new Vector2(0, 45), new Vector2(410, 50));
                UI.Label(b.transform, u.s, 26, Art.Ink, new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(410, 40), TextAnchor.MiddleCenter, false);
                UI.Label(b.transform, can ? u.c() + " xu" : "Tối đa", 32, afford ? (Color)Art.Orange : (Color)Art.Ink, new Vector2(.5f, .5f), new Vector2(0, -48), new Vector2(410, 44));
            }
            BigButton(ok ? "Mở quán ngày " + S.day + " ▶" : "Chơi lại ngày " + S.day + " ▶", -560, () => { overlay.gameObject.SetActive(false); NewDay(); });
            if (st == 3) StartCoroutine(Confetti());
        }
        IEnumerator StarIn(Transform tr, float delay)
        {
            tr.localScale = Vector3.zero; yield return new WaitForSeconds(delay);
            float k = 0; while (k < 1 && tr) { k += Time.deltaTime / .4f; float s = k < .7f ? k / .7f * 1.3f : 1.3f - (k - .7f) / .3f * .3f; tr.localScale = Vector3.one * s; yield return null; }
        }
        IEnumerator Confetti()
        {
            Color[] cols = { Art.Coral, Art.Gold, Art.Mint, Art.Pink, Art.Sky };
            var list = new List<RectTransform>(); var vel = new List<Vector2>();
            for (int i = 0; i < 50; i++)
            {
                var c = UI.Img(overlay, "Conf", Art.Solid(4), new Vector2(.5f, 1), new Vector2(UnityEngine.Random.Range(-540f, 540f), UnityEngine.Random.Range(0f, 300f)), new Vector2(18, 28), cols[i % 5], true);
                list.Add(c.rectTransform); vel.Add(new Vector2(UnityEngine.Random.Range(-60f, 60f), -UnityEngine.Random.Range(500f, 900f)));
            }
            float time = 0;
            while (time < 3.5f)
            {
                time += Time.deltaTime;
                for (int i = 0; i < list.Count; i++) if (list[i]) { list[i].anchoredPosition += vel[i] * Time.deltaTime; list[i].Rotate(0, 0, 360 * Time.deltaTime); }
                yield return null;
            }
            foreach (var r in list) if (r) Destroy(r.gameObject);
        }
    }
}
