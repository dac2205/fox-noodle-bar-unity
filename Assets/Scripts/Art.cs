using System.Collections.Generic;
using UnityEngine;

namespace FoxNoodle
{
    /// <summary>
    /// Procedural sticker-style art: every sprite is drawn in code (no image assets).
    /// Coordinates are top-left origin (y down) for easier authoring.
    /// </summary>
    public static class Art
    {
        public static readonly Color32 Ink = Hex("5A3221");
        public static readonly Color32 Cream = Hex("FFF7E8");
        public static readonly Color32 Coral = Hex("FF7A59");
        public static readonly Color32 Orange = Hex("F27B3C");
        public static readonly Color32 OrangeLight = Hex("FFB070");
        public static readonly Color32 Mint = Hex("9BE3C6");
        public static readonly Color32 Pink = Hex("FFC2C7");
        public static readonly Color32 Gold = Hex("FFD866");
        public static readonly Color32 Danger = Hex("FF5A4E");
        public static readonly Color32 Sky = Hex("A8DDF5");
        public static readonly Color32 Floor = Hex("FFF1D6");
        public static readonly Color32 Wood = Hex("C98A5A");
        public static readonly Color32 Kitchen = Hex("F6D9B0");
        public static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public static Color32 Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        // ---------------- Canvas ----------------
        class Px
        {
            public readonly int W, H;
            public readonly Color32[] C;
            public Px(int w, int h) { W = w; H = h; C = new Color32[w * h]; for (int i = 0; i < C.Length; i++) C[i] = Clear; }

            void Put(int x, int y, Color32 col)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int i = (H - 1 - y) * W + x;
                if (col.a == 255) { C[i] = col; return; }
                var d = C[i];
                float a = col.a / 255f;
                C[i] = new Color32((byte)(col.r * a + d.r * (1 - a)), (byte)(col.g * a + d.g * (1 - a)),
                    (byte)(col.b * a + d.b * (1 - a)), (byte)Mathf.Max(d.a, col.a));
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color32 col)
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                    {
                        float dx = (x + .5f - cx) / rx, dy = (y + .5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Put(x, y, col);
                    }
            }
            public void Circle(float cx, float cy, float r, Color32 col) => Ellipse(cx, cy, r, r, col);
            public void Erase(float cx, float cy, float r)
            {
                for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                    for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                    {
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        float dx = x + .5f - cx, dy = y + .5f - cy;
                        if (dx * dx + dy * dy <= r * r) C[(H - 1 - y) * W + x] = new Color32(0, 0, 0, 0);
                    }
            }

            public void RoundRect(float x0, float y0, float w, float h, float r, Color32 col)
            {
                for (int y = Mathf.FloorToInt(y0); y < Mathf.CeilToInt(y0 + h); y++)
                    for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x0 + w); x++)
                    {
                        float px = x + .5f, py = y + .5f;
                        float qx = Mathf.Max(Mathf.Max(x0 + r - px, px - (x0 + w - r)), 0);
                        float qy = Mathf.Max(Mathf.Max(y0 + r - py, py - (y0 + h - r)), 0);
                        if (qx * qx + qy * qy <= r * r) Put(x, y, col);
                    }
            }

            public void Tri(Vector2 a, Vector2 b, Vector2 c, Color32 col)
            {
                int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        var p = new Vector2(x + .5f, y + .5f);
                        float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
                        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                        if (!(neg && pos)) Put(x, y, col);
                    }
            }
            static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

            // Outlined helpers (sticker look)
            public void OEllipse(float cx, float cy, float rx, float ry, Color32 col, float o = 3)
            { Ellipse(cx, cy, rx + o, ry + o, Ink); Ellipse(cx, cy, rx, ry, col); }
            public void OCircle(float cx, float cy, float r, Color32 col, float o = 3) => OEllipse(cx, cy, r, r, col, o);
            public void OTri(Vector2 a, Vector2 b, Vector2 c, Color32 col, float o = 3)
            {
                var m = (a + b + c) / 3f;
                Vector2 G(Vector2 v) => v + (v - m).normalized * o * 1.6f;
                Tri(G(a), G(b), G(c), Ink); Tri(a, b, c, col);
            }

            // Arc drawn as a chain of dots: from (x0,y) to (x1,y) bending by depth (positive = smile)
            public void Arc(float x0, float x1, float y, float depth, float thick, Color32 col)
            {
                for (int i = 0; i <= 24; i++)
                {
                    float t = i / 24f, x = Mathf.Lerp(x0, x1, t);
                    float yy = y + depth * (1 - (2 * t - 1) * (2 * t - 1));
                    Circle(x, yy, thick, col);
                }
            }
            public void Line(Vector2 a, Vector2 b, float thick, Color32 col)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int i = 0; i <= n; i++) Circle(Mathf.Lerp(a.x, b.x, i / (float)n), Mathf.Lerp(a.y, b.y, i / (float)n), thick, col);
            }

            public Sprite ToSprite(Vector4 border = default)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(C); t.Apply();
                return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            }
        }

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s)) { s = make(); Cache[key] = s; }
            return s;
        }

        // ---------------- UI primitives ----------------
        /// <summary>9-sliced rounded panel with ink outline. Tint via Image.color (fill is white).</summary>
        public static Sprite Panel(int radius = 28, int outline = 6) => Get($"panel{radius}_{outline}", () =>
        {
            int s = radius * 2 + 8; var p = new Px(s, s);
            p.RoundRect(0, 0, s, s, radius, Ink);
            p.RoundRect(outline, outline, s - outline * 2, s - outline * 2, radius - outline, White);
            return p.ToSprite(new Vector4(radius, radius, radius, radius));
        });
        /// <summary>Solid rounded shape (no outline) — used for drop shadows and fills.</summary>
        public static Sprite Solid(int radius = 28) => Get($"solid{radius}", () =>
        {
            int s = radius * 2 + 8; var p = new Px(s, s);
            p.RoundRect(0, 0, s, s, radius, White);
            return p.ToSprite(new Vector4(radius, radius, radius, radius));
        });
        public static Sprite Dot() => Get("dot", () => { var p = new Px(64, 64); p.Circle(32, 32, 31, White); return p.ToSprite(); });

        public static Sprite Stripes() => Get("stripes", () =>
        {
            var p = new Px(128, 64);
            p.RoundRect(0, 0, 64, 64, 0, Coral); p.RoundRect(64, 0, 64, 64, 0, Cream);
            var s = p.ToSprite(); s.texture.wrapMode = TextureWrapMode.Repeat; return s;
        });
        public static Sprite Checker() => Get("checker", () =>
        {
            var p = new Px(64, 64); var a = Floor; var b = Hex("FFE6C2");
            p.RoundRect(0, 0, 32, 32, 0, a); p.RoundRect(32, 32, 32, 32, 0, a);
            p.RoundRect(32, 0, 32, 32, 0, b); p.RoundRect(0, 32, 32, 32, 0, b);
            var s = p.ToSprite(); s.texture.wrapMode = TextureWrapMode.Repeat; s.texture.filterMode = FilterMode.Point; return s;
        });
        public static Sprite Scallop() => Get("scallop", () =>
        {
            var p = new Px(64, 40); p.Circle(32, 2, 33, Ink); p.Circle(32, 0, 30, Coral);
            var s = p.ToSprite(); s.texture.wrapMode = TextureWrapMode.Repeat; return s;
        });
        public static Sprite Star(bool on) => Get("star" + on, () =>
        {
            var p = new Px(96, 96); var col = on ? Hex("FFD23E") : Hex("E8D9C4");
            for (int pass = 0; pass < 2; pass++)
            {
                float R = pass == 0 ? 46 : 40, r = pass == 0 ? 22 : 17; var c = pass == 0 ? Ink : col;
                for (int i = 0; i < 5; i++)
                {
                    float a0 = -Mathf.PI / 2 + i * Mathf.PI * 2 / 5, a1 = a0 + Mathf.PI / 5, a2 = a0 - Mathf.PI / 5;
                    var tip = new Vector2(48 + Mathf.Cos(a0) * R, 50 + Mathf.Sin(a0) * R);
                    var l = new Vector2(48 + Mathf.Cos(a1) * r, 50 + Mathf.Sin(a1) * r);
                    var rr = new Vector2(48 + Mathf.Cos(a2) * r, 50 + Mathf.Sin(a2) * r);
                    p.Tri(tip, l, rr, c);
                }
                p.Circle(48, 50, r + 1, c);
            }
            return p.ToSprite();
        });

        // ---------------- Items ----------------
        public static Sprite Coin() => Get("coin", () => { var p = new Px(64, 64); p.OCircle(32, 32, 26, Hex("FFD23E")); p.Circle(32, 32, 16, Hex("F5B82E")); p.Circle(28, 26, 5, White); return p.ToSprite(); });

        public static Sprite Bowl(bool full) => Get("bowl" + full, () =>
        {
            var p = new Px(200, 140);
            var body = full ? Coral : White; var rim = full ? Hex("FFE08A") : White;
            p.Ellipse(100, 50, 94, 86, Ink);
            p.Ellipse(100, 50, 88, 80, body);
            for (int y = 0; y < 50; y++) for (int x = 0; x < p.W; x++) p.C[(p.H - 1 - y) * p.W + x] = new Color32(0, 0, 0, 0);
            p.OEllipse(100, 50, 90, 22, rim, 5);
            if (full) { p.Ellipse(100, 52, 70, 14, Hex("F5C45E")); p.Ellipse(80, 48, 22, 6, Hex("FFF1B8")); }
            return p.ToSprite();
        });

        public static Sprite Topping(string k) => Get("top" + k, () =>
        {
            var p = new Px(96, 96);
            switch (k)
            {
                case "egg":
                    p.OEllipse(48, 50, 30, 36, White); p.Circle(48, 56, 16, Hex("FFB23E")); p.Circle(43, 51, 4, Hex("FFE08A")); break;
                case "fish":
                    p.OCircle(48, 48, 36, White);
                    for (int i = 0; i < 3; i++) { p.Circle(48 + i * 3, 48, 24 - i * 8, Hex("FF8FB1")); p.Circle(48 + i * 3, 48, 20 - i * 8, White); }
                    p.Circle(54, 48, 5, Hex("FF8FB1")); break;
                case "leaf":
                    foreach (var v in new[] { new Vector2(30, 40), new Vector2(60, 34), new Vector2(46, 64), new Vector2(70, 62) })
                    { p.OCircle(v.x, v.y, 15, Hex("7CC86A")); p.Circle(v.x, v.y, 7, Hex("C9F0B5")); }
                    break;
                case "pork":
                    p.OEllipse(48, 48, 38, 28, Hex("F7A8A0"));
                    p.Ellipse(48, 48, 30, 20, Hex("FFD8CF")); p.Arc(22, 74, 46, 4, 3, Hex("E97C70")); break;
                case "shrimp":
                    p.OCircle(48, 48, 30, Hex("FF8A5C")); p.Erase(56, 56, 17); p.OCircle(48, 48, 30, Hex("FF8A5C")); p.Erase(58, 58, 16);
                    p.Circle(30, 34, 4, Ink); p.OTri(new Vector2(62, 74), new Vector2(84, 66), new Vector2(80, 88), Hex("FF8A5C"), 2); break;
                case "tea":
                    RoundCup(p); break;
            }
            return p.ToSprite();
        });
        static void RoundCup(Px p)
        {
            p.RoundRect(18, 30, 60, 52, 18, Ink); p.RoundRect(24, 34, 48, 42, 14, Mint);
            p.Ellipse(48, 34, 30, 8, Ink); p.Ellipse(48, 34, 25, 5, Hex("9CC46A"));
            p.OCircle(80, 52, 9, Mint);
        }

        public static Sprite Pot(string state) => Get("pot" + state, () =>
        {
            var p = new Px(140, 120);
            var body = state == "burn" ? Hex("4A3A35") : Hex("8E98A6");
            p.OEllipse(70, 70, 56, 40, body);
            p.RoundRect(10, 40, 120, 18, 9, Ink); p.RoundRect(13, 43, 114, 12, 6, Hex("B7C0CC"));
            p.OCircle(10, 70, 9, body, 3); p.OCircle(130, 70, 9, body, 3);
            if (state == "ready" || state == "cook")
            { p.Ellipse(70, 42, 44, 8, Hex("FFE08A")); p.Arc(40, 100, 40, 3, 3, Hex("F5C45E")); }
            if (state == "burn") { p.OCircle(55, 25, 14, Danger, 2); p.OCircle(80, 20, 18, Hex("FF9A3E"), 2); p.Circle(70, 30, 9, Gold); }
            return p.ToSprite();
        });
        public static Sprite Kettle(bool ready) => Get("kettle" + ready, () =>
        {
            var p = new Px(120, 120);
            if (ready) { RoundCup(p); return p.ToSprite(); }
            p.OEllipse(60, 70, 42, 34, Hex("9BE3C6")); p.OCircle(60, 34, 8, Hex("5A3221"));
            p.OTri(new Vector2(98, 62), new Vector2(116, 44), new Vector2(104, 78), Hex("9BE3C6"), 2);
            return p.ToSprite();
        });
        public static Sprite Trash() => Get("trash", () =>
        {
            var p = new Px(100, 110); p.RoundRect(18, 30, 64, 72, 10, Ink); p.RoundRect(23, 34, 54, 63, 8, Hex("BFE6F2"));
            for (int i = 0; i < 3; i++) p.RoundRect(34 + i * 13, 42, 5, 46, 2, Hex("7FB8CC"));
            p.RoundRect(10, 18, 80, 16, 6, Ink); p.RoundRect(14, 21, 72, 10, 4, Hex("BFE6F2")); p.RoundRect(40, 8, 20, 12, 4, Ink);
            return p.ToSprite();
        });
        public static Sprite Lock() => Get("lock", () =>
        {
            var p = new Px(64, 64); p.OCircle(32, 26, 14, Hex("C9B99C")); p.Erase(32, 26, 7);
            p.RoundRect(14, 28, 36, 28, 6, Ink); p.RoundRect(17, 31, 30, 22, 4, Hex("FFD23E")); p.Circle(32, 41, 4, Ink); return p.ToSprite();
        });
        public static Sprite Stool() => Get("stool", () =>
        {
            var p = new Px(120, 110); p.RoundRect(50, 24, 20, 86, 6, Ink); p.RoundRect(54, 24, 12, 82, 4, Wood);
            p.OEllipse(60, 22, 52, 14, Coral); return p.ToSprite();
        });
        public static Sprite Lantern() => Get("lantern", () =>
        {
            var p = new Px(70, 96); p.RoundRect(33, 0, 4, 14, 2, Ink);
            p.OEllipse(35, 54, 28, 34, Hex("FF9A6B")); p.Ellipse(30, 46, 10, 16, Hex("FFD9A0"));
            p.RoundRect(20, 16, 30, 7, 3, Ink); p.RoundRect(20, 86, 30, 7, 3, Ink); return p.ToSprite();
        });

        // ---------------- Characters ----------------
        public enum Mood { Calm, Neutral, Angry, Happy }
        public class Species
        {
            public string Key, Name, Ear; public Color32 C, Inner, Muzzle; public bool HasMuzzle, Patch, Mask, Stripe, Beak, BigNose, Disc;
            public Color32 EarColor;
        }
        public static readonly Species[] Animals =
        {
            new Species{Key="rabbit",Name="Bé Thỏ",Ear="long",C=Hex("F4F0EA"),Inner=Hex("F7B6C2"),Muzzle=White,HasMuzzle=true},
            new Species{Key="bear",Name="Chú Gấu",Ear="round",C=Hex("A8703F"),Inner=Hex("7A4A2F"),Muzzle=Hex("ECC9A0"),HasMuzzle=true},
            new Species{Key="panda",Name="Bé Trúc",Ear="round",C=Hex("FBFBFB"),Inner=Hex("2A2A2E"),EarColor=Hex("2A2A2E"),Muzzle=White,HasMuzzle=true,Patch=true},
            new Species{Key="cat",Name="Mèo Mướp",Ear="pointy",C=Hex("F3A75C"),Inner=Hex("F7B6C2"),Muzzle=Hex("FFF4E2"),HasMuzzle=true,Stripe=true},
            new Species{Key="raccoon",Name="Gấu Mèo",Ear="pointy",C=Hex("9B9CA6"),Inner=Hex("3B3B44"),Muzzle=Hex("F1F1F1"),HasMuzzle=true,Mask=true},
            new Species{Key="frog",Name="Ếch Xanh",Ear="frog",C=Hex("7CC86A"),Inner=Hex("58A548")},
            new Species{Key="owl",Name="Bác Cú",Ear="tuft",C=Hex("8C6B4B"),Inner=Hex("6B5037"),Beak=true,Disc=true},
            new Species{Key="koala",Name="Koa",Ear="fluffy",C=Hex("A9ACB6"),Inner=Hex("F2E6E9"),BigNose=true},
            new Species{Key="hamster",Name="Hams",Ear="small",C=Hex("F5C98A"),Inner=Hex("F7B6C2"),Muzzle=Hex("FFF8EC"),HasMuzzle=true},
        };

        public static Sprite Animal(Species a, Mood m) => Get("an" + a.Key + m, () =>
        {
            var p = new Px(200, 220); var ink = Ink;
            p.Ellipse(100, 212, 54, 8, new Color32(0, 0, 0, 50));
            // body
            p.OEllipse(100, 200, 56, 50, a.C);
            if (a.HasMuzzle) p.Ellipse(100, 192, 26, 20, a.Muzzle);
            // ears
            var ec = a.EarColor.a > 0 ? a.EarColor : a.C;
            switch (a.Ear)
            {
                case "long":
                    p.OEllipse(72, 36, 16, 40, a.C); p.OEllipse(128, 36, 16, 40, a.C);
                    p.Ellipse(72, 40, 8, 28, a.Inner); p.Ellipse(128, 40, 8, 28, a.Inner); break;
                case "round":
                    p.OCircle(48, 56, 22, ec); p.OCircle(152, 56, 22, ec); p.Circle(48, 56, 11, a.Inner); p.Circle(152, 56, 11, a.Inner); break;
                case "pointy":
                    p.OTri(new Vector2(40, 80), new Vector2(48, 20), new Vector2(88, 52), a.C);
                    p.OTri(new Vector2(160, 80), new Vector2(152, 20), new Vector2(112, 52), a.C);
                    p.Tri(new Vector2(50, 64), new Vector2(52, 34), new Vector2(72, 52), a.Inner);
                    p.Tri(new Vector2(150, 64), new Vector2(148, 34), new Vector2(128, 52), a.Inner); break;
                case "tuft":
                    p.OTri(new Vector2(48, 68), new Vector2(44, 28), new Vector2(80, 52), a.Inner);
                    p.OTri(new Vector2(152, 68), new Vector2(156, 28), new Vector2(120, 52), a.Inner); break;
                case "fluffy":
                    p.OCircle(40, 72, 30, a.C); p.OCircle(160, 72, 30, a.C); p.Circle(42, 74, 16, a.Inner); p.Circle(158, 74, 16, a.Inner); break;
                case "small":
                    p.OCircle(56, 60, 16, a.C); p.OCircle(144, 60, 16, a.C); p.Circle(56, 60, 8, a.Inner); p.Circle(144, 60, 8, a.Inner); break;
                case "frog":
                    p.OCircle(66, 56, 24, a.C); p.OCircle(134, 56, 24, a.C); break;
            }
            // head
            p.OEllipse(100, 104, 62, 56, a.C);
            if (a.Ear == "frog") { p.Circle(66, 56, 20, a.C); p.Circle(134, 56, 20, a.C); }
            if (a.Stripe) { p.Line(new Vector2(88, 52), new Vector2(92, 68), 3, Hex("D9843A")); p.Line(new Vector2(100, 50), new Vector2(100, 68), 3, Hex("D9843A")); p.Line(new Vector2(112, 52), new Vector2(108, 68), 3, Hex("D9843A")); }
            if (a.Disc) { p.Ellipse(76, 104, 26, 28, Hex("EAD6B2")); p.Ellipse(124, 104, 26, 28, Hex("EAD6B2")); }
            if (a.Mask) { p.Ellipse(74, 100, 30, 14, Hex("3B3B44")); p.Ellipse(126, 100, 30, 14, Hex("3B3B44")); }
            if (a.Patch) { p.Ellipse(74, 102, 15, 19, Hex("2A2A2E")); p.Ellipse(126, 102, 15, 19, Hex("2A2A2E")); }
            if (a.HasMuzzle) p.Ellipse(100, 128, 28, 20, a.Muzzle);
            // eyes
            bool frog = a.Ear == "frog"; float ey = frog ? 56 : 102, ex = frog ? 34 : 24;
            var eyeLine = (a.Mask || a.Patch) ? White : ink;
            if (m == Mood.Happy)
            {
                p.Arc(100 - ex - 10, 100 - ex + 10, ey + 2, -8, 3, eyeLine); p.Arc(100 + ex - 10, 100 + ex + 10, ey + 2, -8, 3, eyeLine);
            }
            else
            {
                p.Circle(100 - ex, ey, 9, ink); p.Circle(100 + ex, ey, 9, ink);
                p.Circle(103 - ex, ey - 3, 3.2f, White); p.Circle(103 + ex, ey - 3, 3.2f, White);
                if (m == Mood.Angry)
                {
                    p.Line(new Vector2(100 - ex - 14, ey - 22), new Vector2(100 - ex + 10, ey - 12), 3, eyeLine);
                    p.Line(new Vector2(100 + ex + 14, ey - 22), new Vector2(100 + ex - 10, ey - 12), 3, eyeLine);
                }
            }
            // cheeks
            var ck = new Color32(255, 123, 138, (byte)(m == Mood.Angry ? 200 : 110));
            p.Ellipse(54, 128, 12, 7, ck); p.Ellipse(146, 128, 12, 7, ck);
            // nose / beak
            if (a.Beak) p.OTri(new Vector2(90, 116), new Vector2(110, 116), new Vector2(100, 134), Hex("F0A830"), 2);
            else if (a.BigNose) p.Ellipse(100, 122, 14, 16, Hex("3B3B44"));
            else if (!frog) p.Ellipse(100, 120, 8, 6, ink);
            // mouth
            float my = frog ? 124 : (a.Beak ? 142 : 136), mw = frog ? 28 : 12;
            if (m == Mood.Happy || m == Mood.Calm) p.Arc(100 - mw, 100 + mw, my - 4, frog ? 12 : 8, 2.5f, ink);
            else if (m == Mood.Angry) p.Arc(100 - mw, 100 + mw, my + 4, -7, 2.5f, ink);
            else p.Line(new Vector2(100 - mw + 2, my), new Vector2(100 + mw - 2, my), 2.5f, ink);
            if (m == Mood.Angry)
            {
                p.Line(new Vector2(160, 36), new Vector2(176, 24), 3, Danger); p.Line(new Vector2(170, 46), new Vector2(188, 40), 3, Danger);
            }
            return p.ToSprite();
        });

        public static Sprite FoxChef() => Get("fox", () =>
        {
            var p = new Px(200, 260); var c = Hex("F08A3C");
            p.Ellipse(100, 252, 56, 8, new Color32(0, 0, 0, 50));
            // tail
            p.OEllipse(168, 196, 22, 44, c); p.Ellipse(172, 166, 12, 16, White);
            // body (chef coat)
            p.OEllipse(100, 236, 54, 52, White);
            p.Circle(100, 214, 4, Hex("C9B99C")); p.Circle(100, 234, 4, Hex("C9B99C"));
            p.RoundRect(62, 184, 76, 14, 7, Hex("C0392B"));
            // ears
            p.OTri(new Vector2(36, 112), new Vector2(44, 56), new Vector2(84, 88), c);
            p.OTri(new Vector2(164, 112), new Vector2(156, 56), new Vector2(116, 88), c);
            p.Tri(new Vector2(46, 98), new Vector2(50, 70), new Vector2(68, 88), Ink);
            p.Tri(new Vector2(154, 98), new Vector2(150, 70), new Vector2(132, 88), Ink);
            // head
            p.OEllipse(100, 124, 68, 56, c);
            p.Ellipse(70, 146, 30, 24, White); p.Ellipse(130, 146, 30, 24, White); p.Ellipse(100, 158, 30, 22, White);
            // face
            p.Arc(64, 84, 122, -8, 3, Ink); p.Arc(116, 136, 122, -8, 3, Ink);
            p.Ellipse(58, 140, 10, 6, new Color32(255, 123, 138, 120)); p.Ellipse(142, 140, 10, 6, new Color32(255, 123, 138, 120));
            p.Ellipse(100, 148, 9, 6, Ink); p.Arc(88, 112, 158, 7, 2.5f, Ink);
            // hat
            p.RoundRect(57, 58, 86, 32, 6, Ink); p.RoundRect(61, 61, 78, 26, 4, White);
            p.OCircle(72, 44, 22, White); p.OCircle(128, 44, 22, White); p.OCircle(100, 30, 28, White);
            p.Circle(72, 44, 22, White); p.Circle(128, 44, 22, White); p.RoundRect(61, 50, 78, 36, 4, White);
            return p.ToSprite();
        });
    }
}
