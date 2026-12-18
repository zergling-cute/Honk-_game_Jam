using System.Collections.Generic;
using UnityEngine;

namespace Honk
{
    /// <summary>거리 함수(음수 = 도형 안쪽). 좌표는 0~1, y가 위쪽.</summary>
    public delegate float Sdf(float u, float v);

    public enum IconId
    {
        Goose, Farmer, AngryFarmer, Net, Megaphone, Corn, Feather, Star, Check, Cross,
        Hourglass, Lightning, Restart, Tap, ArrowsLR, ArrowUp, Hay,
        Settings, Resume, SoundOn, SoundOff, Home,
        GooseSurprised, GooseDrool,
        FarmerFeathers, FarmerMud, FarmerDizzy, GooseMock, GooseNetted,
        GooseFeatherDrop,
        GooseBoost, Sfx, Music, Vibrate, Exit,
        Heart,
    }

    /// <summary>
    /// HUD 아이콘을 코드로 그린다. 글자 대신 그림으로 표현하기 위한 것으로,
    /// 이미지 파일 없이 실행 시 한 번 그려서 캐시한다.
    /// </summary>
    public static class HonkIcons
    {
        static readonly Dictionary<IconId, Sprite> cache = new Dictionary<IconId, Sprite>();
        static HonkArtSet art;

        /// <summary>아트 세트에 이미지가 들어 있으면 그 이미지를 쓰고, 없으면 코드로 그린 그림을 쓴다.</summary>
        public static void SetArt(HonkArtSet artSet) => art = artSet;

        /// <summary>아트 세트에 이 아이콘의 그림이 들어 있는지</summary>
        public static bool HasCustom(IconId id) => art && art.GetIcon(id);

        /// <summary>버튼 그림이 버튼 모양(배경)까지 포함하는지</summary>
        public static bool IsFullButton(IconId id) => HasCustom(id) && art.buttonIconsIncludeBackground;

        static readonly Color Ink = Hex(0x2b221a);
        static readonly Color White = Hex(0xfbfaf5);
        static readonly Color Wing = Hex(0xdcdcd6);
        static readonly Color Orange = Hex(0xf28c28);
        static readonly Color Red = Hex(0xd63031);
        static readonly Color Skin = Hex(0xf1c9a0);
        static readonly Color Straw = Hex(0xe8c45c);
        static readonly Color Brown = Hex(0x8a6038);
        static readonly Color LightBrown = Hex(0xb98a55);
        static readonly Color Yellow = Hex(0xffd23f);
        static readonly Color DarkYellow = Hex(0xe0a020);
        static readonly Color Green = Hex(0x5aa43c);
        static readonly Color LightGreen = Hex(0x8fcf5a);
        static readonly Color AngryRed = Hex(0xe0483a);
        static readonly Color Pink = new Color(0.949f, 0.608f, 0.608f, 0.8f);
        static readonly Color Grey = Hex(0x9a9a9a);
        static readonly Color Metal = Hex(0x3a3a3a);
        static readonly Color Nose = Hex(0xe79f7a);
        static readonly Color Glass = Hex(0xcfe8f5);
        static readonly Color Vein = Hex(0xc81e1e);
        static readonly Color GearGrey = Hex(0xe9e6df);
        static readonly Color Drop = Hex(0x8fd3ff);
        static readonly Color MouthDark = Hex(0x7a2a1a);
        static readonly Color Boot = Hex(0x46342a);
        static readonly Color Overalls = Hex(0x3a62a8);
        static readonly Color Mud = Hex(0x6b4a2a);
        static readonly Color MudLight = Hex(0x8a6038);
        static readonly Color Tongue = Hex(0xf07a8a);

        public static Sprite Get(IconId id)
        {
            if (art)
            {
                var custom = art.GetIcon(id);
                if (custom) return custom;
            }
            if (cache.TryGetValue(id, out var sprite) && sprite) return sprite;
            int size = id == IconId.AngryFarmer ? 256 : 160;
            var c = new IconCanvas(size);
            Draw(id, c);
            sprite = c.ToSprite("HonkIcon_" + id);
            cache[id] = sprite;
            return sprite;
        }

        public static IconId For(ItemType type)
        {
            switch (type)
            {
                case ItemType.Net: return IconId.Net;
                case ItemType.Megaphone: return IconId.Megaphone;
                default: return IconId.Corn;
            }
        }

        static void Draw(IconId id, IconCanvas c)
        {
            switch (id)
            {
                case IconId.Goose: Goose(c); break;
                case IconId.Farmer: FarmerFace(c); break;
                case IconId.AngryFarmer: AngryFarmer(c); break;
                case IconId.Net: Net(c); break;
                case IconId.Megaphone: MegaphoneIcon(c); break;
                case IconId.Corn: Corn(c); break;
                case IconId.Feather: Feather(c); break;
                case IconId.Star: c.Outlined(Star(0.5f, 0.5f, 0.44f, 0.19f), Yellow, 0.035f); break;
                case IconId.Check: c.Outlined(Union(Seg(0.18f, 0.52f, 0.40f, 0.28f, 0.075f), Seg(0.40f, 0.28f, 0.84f, 0.76f, 0.075f)), Green); break;
                case IconId.Cross: c.Outlined(Union(Seg(0.22f, 0.22f, 0.78f, 0.78f, 0.075f), Seg(0.22f, 0.78f, 0.78f, 0.22f, 0.075f)), Red); break;
                case IconId.Hourglass: Hourglass(c); break;
                case IconId.Lightning: c.Outlined(Poly(0.58f, 0.95f, 0.22f, 0.45f, 0.46f, 0.45f, 0.38f, 0.05f, 0.80f, 0.58f, 0.54f, 0.58f), Yellow); break;
                case IconId.Restart: Restart(c); break;
                case IconId.Tap: Tap(c); break;
                case IconId.ArrowsLR:
                    c.Outlined(Union(Seg(0.2f, 0.5f, 0.8f, 0.5f, 0.05f), Poly(0.04f, 0.5f, 0.26f, 0.68f, 0.26f, 0.32f),
                        Poly(0.96f, 0.5f, 0.74f, 0.68f, 0.74f, 0.32f)), White);
                    break;
                case IconId.ArrowUp:
                    c.Outlined(Union(Seg(0.5f, 0.12f, 0.5f, 0.7f, 0.06f), Poly(0.5f, 0.96f, 0.26f, 0.64f, 0.74f, 0.64f)), White);
                    break;
                case IconId.Settings: Gear(c); break;
                case IconId.GooseSurprised: GooseSurprised(c); break;
                case IconId.GooseDrool: GooseDrool(c); break;
                case IconId.FarmerFeathers: FarmerFeathers(c); break;
                case IconId.FarmerMud: FarmerMud(c); break;
                case IconId.FarmerDizzy: FarmerDizzy(c); break;
                case IconId.GooseMock: GooseMock(c); break;
                case IconId.GooseNetted: GooseNetted(c); break;
                case IconId.GooseFeatherDrop: GooseFeatherDrop(c); break;
                case IconId.Resume: c.Outlined(Poly(0.30f, 0.18f, 0.30f, 0.82f, 0.84f, 0.50f), White); break;
                case IconId.SoundOn: Speaker(c, false); break;
                case IconId.SoundOff: Speaker(c, true); break;
                case IconId.Home:
                    c.Outlined(Union(Poly(0.10f, 0.52f, 0.50f, 0.90f, 0.90f, 0.52f), Box(0.5f, 0.33f, 0.29f, 0.23f, 0.02f)), White);
                    c.Fill(Box(0.5f, 0.24f, 0.08f, 0.14f, 0.02f), Brown);
                    break;
                case IconId.GooseBoost: GooseMock(c); break;
                case IconId.Heart:
                    c.Outlined(Union(Circle(0.34f, 0.62f, 0.2f), Circle(0.66f, 0.62f, 0.2f), Poly(0.165f, 0.52f, 0.5f, 0.12f, 0.835f, 0.52f)), Hex(0xff5c8a));
                    break;
                case IconId.Sfx: Speaker(c, false); break;
                case IconId.Music:
                    c.Outlined(Union(Ellipse(0.30f, 0.24f, 0.13f, 0.10f), Ellipse(0.70f, 0.32f, 0.13f, 0.10f),
                        Box(0.41f, 0.50f, 0.035f, 0.27f), Box(0.81f, 0.58f, 0.035f, 0.27f),
                        Poly(0.38f, 0.70f, 0.84f, 0.82f, 0.84f, 0.70f, 0.38f, 0.60f)), White);
                    break;
                case IconId.Vibrate:
                    c.Outlined(Box(0.5f, 0.5f, 0.16f, 0.32f, 0.05f), White);
                    c.Fill(Box(0.5f, 0.53f, 0.10f, 0.22f, 0.02f), Brown);
                    c.Fill(Union(Inter(Ring(0.5f, 0.5f, 0.30f, 0.025f), Half(1f, 0f, 0.74f)), Inter(Ring(0.5f, 0.5f, 0.30f, 0.025f), Half(-1f, 0f, -0.26f))), White);
                    break;
                case IconId.Exit:
                    c.Outlined(Union(Box(0.36f, 0.5f, 0.14f, 0.30f, 0.02f), Seg(0.50f, 0.5f, 0.74f, 0.5f, 0.05f), Poly(0.70f, 0.66f, 0.90f, 0.5f, 0.70f, 0.34f)), White);
                    break;
                case IconId.Hay:
                    c.Outlined(Box(0.5f, 0.36f, 0.40f, 0.24f, 0.05f), Straw);
                    c.Fill(Union(Box(0.32f, 0.36f, 0.025f, 0.24f), Box(0.68f, 0.36f, 0.025f, 0.24f)), Brown);
                    break;
            }
        }

        // ---------------------------------------------------------------- 아이콘

        static void Goose(IconCanvas c)
        {
            c.Outlined(Union(Seg(0.40f, 0.16f, 0.37f, 0.05f, 0.022f), Seg(0.50f, 0.16f, 0.53f, 0.05f, 0.022f)), Orange, 0.025f);
            var body = Union(Ellipse(0.42f, 0.30f, 0.30f, 0.18f, -8f), Poly(0.16f, 0.33f, 0.03f, 0.46f, 0.22f, 0.40f),
                Seg(0.56f, 0.36f, 0.62f, 0.66f, 0.075f), Circle(0.65f, 0.73f, 0.12f));
            c.Outlined(Poly(0.73f, 0.79f, 0.94f, 0.72f, 0.73f, 0.65f), Orange);
            c.Outlined(body, White);
            c.Fill(Ellipse(0.36f, 0.31f, 0.17f, 0.085f, -8f), Wing);
            c.Fill(Seg(0.54f, 0.50f, 0.68f, 0.53f, 0.028f), Red);
            c.Fill(Circle(0.68f, 0.77f, 0.024f), Ink);
        }

        static void FarmerFace(IconCanvas c)
        {
            const float cx = 0.5f;
            c.Outlined(Circle(cx, 0.40f, 0.30f), Skin);
            c.Outlined(Union(Ellipse(cx, 0.62f, 0.45f, 0.085f), Box(cx, 0.75f, 0.22f, 0.13f, 0.06f)), Straw);
            c.Fill(Box(cx, 0.665f, 0.215f, 0.03f), Red);
            c.Fill(Circle(cx - 0.1f, 0.42f, 0.035f), Ink);
            c.Fill(Circle(cx + 0.1f, 0.42f, 0.035f), Ink);
            c.Fill(Circle(cx - 0.17f, 0.33f, 0.045f), Pink);
            c.Fill(Circle(cx + 0.17f, 0.33f, 0.045f), Pink);
            c.Fill(Circle(cx, 0.34f, 0.04f), Nose);
            c.Fill(Inter(Ring(cx, 0.32f, 0.12f, 0.018f), Half(0f, -1f, -0.27f)), Ink);
        }

        /// <summary>화난 농부: 빨간 얼굴, 찌푸린 눈썹, 입에 댄 확성기, 머리 위 김과 분노 표시.</summary>
        static void AngryFarmer(IconCanvas c)
        {
            const float cx = 0.36f, cy = 0.40f, r = 0.26f;
            c.Outlined(Circle(0.06f, 0.60f, 0.045f), White, 0.016f);
            c.Outlined(Circle(0.03f, 0.70f, 0.03f), White, 0.016f);
            c.Outlined(Circle(0.68f, 0.66f, 0.04f), White, 0.016f);
            c.Outlined(Circle(0.73f, 0.75f, 0.028f), White, 0.016f);

            c.Outlined(Circle(cx, cy, r), AngryRed);
            c.Outlined(Union(Ellipse(cx, cy + 0.20f, 0.32f, 0.07f), Box(cx, cy + 0.32f, 0.17f, 0.11f, 0.05f)), Straw);
            c.Fill(Box(cx, cy + 0.245f, 0.165f, 0.026f), Red);

            c.Fill(Union(Seg(cx - 0.17f, cy + 0.12f, cx - 0.04f, cy + 0.06f, 0.028f),
                Seg(cx + 0.17f, cy + 0.12f, cx + 0.04f, cy + 0.06f, 0.028f)), Ink);
            c.Outlined(Union(Circle(cx - 0.09f, cy + 0.01f, 0.042f), Circle(cx + 0.09f, cy + 0.01f, 0.042f)), White, 0.014f);
            c.Fill(Union(Circle(cx - 0.08f, cy, 0.02f), Circle(cx + 0.08f, cy, 0.02f)), Ink);
            AngerMark(c, 0.62f, 0.86f, 0.075f, Vein);

            c.Outlined(Circle(cx + 0.14f, cy - 0.17f, 0.045f), AngryRed, 0.02f);
            c.Outlined(Poly(cx - 0.01f, cy - 0.07f, cx - 0.01f, cy - 0.14f, 0.76f, cy - 0.23f, 0.76f, cy + 0.02f), Yellow);
            c.Outlined(Ellipse(0.77f, cy - 0.105f, 0.035f, 0.135f), DarkYellow);
            for (int i = 0; i < 2; i++)
            {
                float rr = i == 0 ? 0.07f : 0.12f;
                c.Fill(Inter(Ring(0.80f, cy - 0.105f, rr + 0.04f, 0.013f), Half(1f, 0f, 0.83f)), Ink);
            }
        }

        static void AngerMark(IconCanvas c, float cx, float cy, float s, Color col)
        {
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iy = 0; iy < 2; iy++)
                {
                    float sx = ix == 0 ? -1f : 1f;
                    float sy = iy == 0 ? -1f : 1f;
                    float ox = cx + sx * s, oy = cy + sy * s;
                    c.Fill(Inter(Ring(ox, oy, s * 0.8f, s * 0.22f),
                        Inter(Half(-sx, 0f, -sx * ox), Half(0f, -sy, -sy * oy))), col);
                }
            }
        }

        static void Net(IconCanvas c)
        {
            c.Outlined(Seg(0.18f, 0.12f, 0.44f, 0.42f, 0.035f), Brown);
            var lines = new Sdf[12];
            for (int i = 0; i < 6; i++)
            {
                float k = i * 0.08f;
                lines[i] = Seg(0.30f + k, 0.30f, 0.30f + k, 0.92f, 0.010f);
                lines[i + 6] = Seg(0.30f, 0.36f + k, 0.92f, 0.36f + k, 0.010f);
            }
            c.Fill(Inter(Union(lines), Circle(0.61f, 0.62f, 0.25f)), LightBrown);
            c.Outlined(Ring(0.61f, 0.62f, 0.26f, 0.03f), Brown, 0.02f);
        }

        static void MegaphoneIcon(IconCanvas c)
        {
            c.Outlined(Box(0.34f, 0.33f, 0.04f, 0.1f, 0.015f), Metal);
            c.Outlined(Box(0.13f, 0.5f, 0.06f, 0.08f, 0.02f), Metal);
            c.Outlined(Poly(0.18f, 0.58f, 0.18f, 0.42f, 0.70f, 0.20f, 0.70f, 0.80f), Yellow);
            c.Outlined(Ellipse(0.71f, 0.5f, 0.06f, 0.3f), DarkYellow);
            c.Fill(Inter(Ring(0.74f, 0.5f, 0.14f, 0.016f), Half(1f, 0f, 0.78f)), Ink);
            c.Fill(Inter(Ring(0.74f, 0.5f, 0.21f, 0.016f), Half(1f, 0f, 0.78f)), Ink);
        }

        static void Corn(IconCanvas c)
        {
            c.Outlined(Union(Poly(0.40f, 0.10f, 0.18f, 0.55f, 0.48f, 0.30f), Poly(0.46f, 0.10f, 0.78f, 0.48f, 0.50f, 0.30f)), Green);
            var cob = Ellipse(0.48f, 0.58f, 0.15f, 0.32f, -15f);
            c.Outlined(cob, Yellow);
            float a = -15f * Mathf.Deg2Rad;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Sdf inside = (u, v) => cob(u, v) + 0.02f;
            for (int i = -2; i <= 2; i++)
            {
                for (int j = -5; j <= 5; j++)
                {
                    float x = i * 0.055f, y = j * 0.05f;
                    float px = 0.48f + x * ca - y * sa;
                    float py = 0.58f + x * sa + y * ca;
                    c.Fill(Inter(Circle(px, py, 0.016f), inside), DarkYellow);
                }
            }
            c.Fill(Poly(0.44f, 0.12f, 0.30f, 0.42f, 0.47f, 0.28f), LightGreen);
        }

        static void Feather(IconCanvas c)
        {
            c.Outlined(Ellipse(0.52f, 0.56f, 0.15f, 0.36f, -30f), White);
            c.Fill(Seg(0.30f, 0.18f, 0.68f, 0.84f, 0.012f), Grey);
        }

        static void Hourglass(IconCanvas c)
        {
            c.Outlined(Union(Box(0.5f, 0.88f, 0.3f, 0.04f, 0.02f), Box(0.5f, 0.12f, 0.3f, 0.04f, 0.02f)), Brown);
            c.Outlined(Union(Poly(0.25f, 0.84f, 0.75f, 0.84f, 0.5f, 0.5f), Poly(0.25f, 0.16f, 0.75f, 0.16f, 0.5f, 0.5f)), Glass);
            c.Fill(Union(Poly(0.36f, 0.72f, 0.64f, 0.72f, 0.5f, 0.55f), Poly(0.30f, 0.18f, 0.70f, 0.18f, 0.5f, 0.36f)), Yellow);
        }

        /// <summary>정면 거위 머리(표정 아이콘 공통)</summary>
        static void GooseHead(IconCanvas c)
        {
            c.Outlined(Union(Circle(0.5f, 0.6f, 0.29f), Box(0.5f, 0.2f, 0.15f, 0.2f, 0.06f)), White);
            c.Fill(Box(0.5f, 0.27f, 0.155f, 0.035f), Red);
        }

        /// <summary>깜짝 놀란 거위: 크게 뜬 눈, 벌린 부리, 땀방울</summary>
        static void GooseSurprised(IconCanvas c)
        {
            GooseHead(c);
            c.Outlined(Union(Circle(0.38f, 0.67f, 0.085f), Circle(0.62f, 0.67f, 0.085f)), White, 0.02f);
            c.Fill(Union(Circle(0.38f, 0.67f, 0.03f), Circle(0.62f, 0.67f, 0.03f)), Ink);
            c.Outlined(Ellipse(0.5f, 0.46f, 0.14f, 0.085f), Orange, 0.022f);
            c.Fill(Ellipse(0.5f, 0.45f, 0.08f, 0.045f), MouthDark);
            c.Outlined(Union(Circle(0.80f, 0.76f, 0.04f), Poly(0.76f, 0.77f, 0.84f, 0.77f, 0.80f, 0.87f)), Drop, 0.016f);
        }

        /// <summary>군침 흘리는 거위: 행복하게 감은 눈, 볼 터치, 부리 아래 침방울</summary>
        static void GooseDrool(IconCanvas c)
        {
            GooseHead(c);
            c.Fill(Inter(Ring(0.38f, 0.63f, 0.06f, 0.018f), Half(0f, 1f, 0.64f)), Ink);
            c.Fill(Inter(Ring(0.62f, 0.63f, 0.06f, 0.018f), Half(0f, 1f, 0.64f)), Ink);
            c.Fill(Union(Circle(0.28f, 0.54f, 0.045f), Circle(0.72f, 0.54f, 0.045f)), Pink);
            c.Outlined(Ellipse(0.5f, 0.47f, 0.14f, 0.065f), Orange, 0.022f);
            c.Fill(Seg(0.40f, 0.465f, 0.60f, 0.465f, 0.008f), Hex(0xb8651a));
            c.Outlined(Union(Circle(0.60f, 0.32f, 0.035f), Poly(0.566f, 0.33f, 0.634f, 0.33f, 0.60f, 0.43f)), Drop, 0.014f);
        }

        /// <summary>밀짚모자 쓴 농부 머리 (중심, 반지름, 얼굴색)</summary>
        static void FarmerHead(IconCanvas c, float cx, float cy, float r, Color face)
        {
            c.Outlined(Circle(cx, cy, r), face);
            c.Outlined(Union(Ellipse(cx, cy + r * 0.72f, r * 1.45f, r * 0.27f), Box(cx, cy + r * 1.12f, r * 0.72f, r * 0.42f, r * 0.2f)), Straw);
            c.Fill(Box(cx, cy + r * 0.88f, r * 0.7f, r * 0.1f), Red);
        }

        static Sdf Teardrop(float x, float y, float r) =>
            Union(Circle(x, y, r), Poly(x - r * 0.8f, y + r * 0.3f, x + r * 0.8f, y + r * 0.3f, x, y + r * 2.6f));

        /// <summary>깃털 더미에 파묻혀 손을 흔드는 농부</summary>
        static void FarmerFeathers(IconCanvas c)
        {
            c.Outlined(Seg(0.66f, 0.36f, 0.80f, 0.62f, 0.045f), Skin);
            c.Outlined(Circle(0.81f, 0.67f, 0.065f), Skin);
            var sector = Inter(Half(1f, 0f, 0.86f), Half(0f, 1f, 0.6f));
            c.Fill(Inter(Ring(0.81f, 0.67f, 0.12f, 0.012f), sector), Ink);
            c.Fill(Inter(Ring(0.81f, 0.67f, 0.17f, 0.012f), sector), Ink);

            FarmerHead(c, 0.44f, 0.50f, 0.2f, Skin);
            c.Fill(Inter(Ring(0.37f, 0.50f, 0.04f, 0.014f), Half(0f, 1f, 0.505f)), Ink);
            c.Fill(Inter(Ring(0.51f, 0.50f, 0.04f, 0.014f), Half(0f, 1f, 0.505f)), Ink);
            c.Fill(Union(Circle(0.31f, 0.44f, 0.03f), Circle(0.57f, 0.44f, 0.03f)), Pink);
            c.Fill(Inter(Ring(0.44f, 0.43f, 0.06f, 0.012f), Half(0f, -1f, -0.41f)), Ink);

            float[] pile =
            {
                0.12f, 0.22f, -60f, 0.26f, 0.30f, -30f, 0.40f, 0.26f, 10f, 0.56f, 0.30f, 40f,
                0.70f, 0.24f, 70f, 0.84f, 0.20f, 100f, 0.20f, 0.12f, -80f, 0.36f, 0.14f, -20f,
                0.52f, 0.12f, 20f, 0.68f, 0.12f, 60f, 0.84f, 0.10f, 90f, 0.46f, 0.34f, -5f,
            };
            for (int i = 0; i < pile.Length; i += 3)
            {
                float x = pile[i], y = pile[i + 1], a = pile[i + 2];
                c.Outlined(Ellipse(x, y, 0.06f, 0.13f, a), White, 0.016f);
                float s = Mathf.Sin(-a * Mathf.Deg2Rad) * 0.1f, k = Mathf.Cos(-a * Mathf.Deg2Rad) * 0.1f;
                c.Fill(Seg(x - s, y - k, x + s, y + k, 0.005f), Grey);
            }
            c.Outlined(Ellipse(0.18f, 0.78f, 0.035f, 0.08f, 30f), White, 0.012f);
            c.Outlined(Ellipse(0.70f, 0.90f, 0.035f, 0.08f, -40f), White, 0.012f);
            c.Outlined(Ellipse(0.10f, 0.58f, 0.035f, 0.08f, 70f), White, 0.012f);
        }

        /// <summary>진흙 구덩이를 밟고 곤란해하는 농부 (허우적대는 팔, 땀, 튀는 진흙)</summary>
        static void FarmerMud(IconCanvas c)
        {
            c.Outlined(Ellipse(0.5f, 0.13f, 0.44f, 0.1f), Mud);
            c.Fill(Ellipse(0.5f, 0.15f, 0.3f, 0.05f), MudLight);
            c.Outlined(Union(Seg(0.36f, 0.42f, 0.16f, 0.58f, 0.04f), Seg(0.64f, 0.42f, 0.84f, 0.56f, 0.04f)), Skin);
            c.Outlined(Box(0.5f, 0.32f, 0.16f, 0.14f, 0.05f), Overalls);
            c.Outlined(Union(Box(0.42f, 0.15f, 0.06f, 0.05f, 0.02f), Box(0.58f, 0.15f, 0.06f, 0.05f, 0.02f)), Boot);
            c.Fill(Ellipse(0.5f, 0.12f, 0.36f, 0.045f), Mud);
            FarmerHead(c, 0.5f, 0.60f, 0.19f, Skin);
            c.Fill(Union(Seg(0.39f, 0.66f, 0.46f, 0.69f, 0.012f), Seg(0.61f, 0.66f, 0.54f, 0.69f, 0.012f)), Ink);
            c.Fill(Union(Circle(0.43f, 0.62f, 0.022f), Circle(0.57f, 0.62f, 0.022f)), Ink);
            c.Fill(Union(Seg(0.43f, 0.53f, 0.47f, 0.555f, 0.01f), Seg(0.47f, 0.555f, 0.51f, 0.53f, 0.01f), Seg(0.51f, 0.53f, 0.55f, 0.555f, 0.01f)), Ink);
            c.Outlined(Teardrop(0.70f, 0.66f, 0.03f), Drop, 0.012f);
            c.Outlined(Circle(0.12f, 0.30f, 0.03f), Mud, 0.012f);
            c.Outlined(Circle(0.88f, 0.32f, 0.025f), Mud, 0.012f);
            c.Outlined(Circle(0.20f, 0.40f, 0.02f), Mud, 0.012f);
            c.Outlined(Circle(0.80f, 0.42f, 0.018f), Mud, 0.012f);
        }

        /// <summary>장애물에 부딪혀 어질어질한 농부 (빙글 눈, 머리 위 별)</summary>
        static void FarmerDizzy(IconCanvas c)
        {
            FarmerHead(c, 0.5f, 0.42f, 0.27f, Skin);
            c.Fill(Union(Ring(0.41f, 0.44f, 0.045f, 0.01f), Ring(0.41f, 0.44f, 0.018f, 0.009f),
                Ring(0.59f, 0.44f, 0.045f, 0.01f), Ring(0.59f, 0.44f, 0.018f, 0.009f)), Ink);
            c.Fill(Union(Seg(0.43f, 0.30f, 0.47f, 0.33f, 0.011f), Seg(0.47f, 0.33f, 0.51f, 0.30f, 0.011f),
                Seg(0.51f, 0.30f, 0.55f, 0.33f, 0.011f), Seg(0.55f, 0.33f, 0.59f, 0.30f, 0.011f)), Ink);
            c.Outlined(Star(0.18f, 0.86f, 0.07f, 0.03f), Yellow, 0.014f);
            c.Outlined(Star(0.5f, 0.92f, 0.07f, 0.03f), Yellow, 0.014f);
            c.Outlined(Star(0.82f, 0.86f, 0.07f, 0.03f), Yellow, 0.014f);
        }

        /// <summary>투망을 피하고 깔깔 비웃는 거위 (찡그린 눈, 벌린 부리, 웃음 눈물, 가리키는 날개)</summary>
        static void GooseMock(IconCanvas c)
        {
            GooseHead(c);
            c.Fill(Union(Seg(0.32f, 0.71f, 0.42f, 0.67f, 0.016f), Seg(0.32f, 0.63f, 0.42f, 0.67f, 0.016f),
                Seg(0.68f, 0.71f, 0.58f, 0.67f, 0.016f), Seg(0.68f, 0.63f, 0.58f, 0.67f, 0.016f)), Ink);
            c.Outlined(Teardrop(0.24f, 0.60f, 0.028f), Drop, 0.012f);
            c.Outlined(Union(Ellipse(0.5f, 0.51f, 0.16f, 0.05f), Ellipse(0.5f, 0.40f, 0.13f, 0.07f)), Orange, 0.022f);
            c.Fill(Ellipse(0.5f, 0.455f, 0.11f, 0.04f), MouthDark);
            c.Fill(Ellipse(0.5f, 0.435f, 0.06f, 0.022f), Tongue);
            c.Outlined(Ellipse(0.86f, 0.36f, 0.06f, 0.13f, 35f), White, 0.018f);
        }

        /// <summary>투망에 걸려 뾰로통한 거위</summary>
        static void GooseNetted(IconCanvas c)
        {
            GooseHead(c);
            c.Fill(Union(Seg(0.32f, 0.66f, 0.44f, 0.66f, 0.016f), Seg(0.56f, 0.66f, 0.68f, 0.66f, 0.016f),
                Seg(0.32f, 0.72f, 0.44f, 0.69f, 0.014f), Seg(0.68f, 0.72f, 0.56f, 0.69f, 0.014f)), Ink);
            c.Outlined(Ellipse(0.5f, 0.48f, 0.14f, 0.06f), Orange, 0.022f);
            var lines = new Sdf[18];
            for (int i = 0; i < 9; i++)
            {
                float k = 0.14f + i * 0.09f;
                lines[i] = Seg(k, 0.05f, k, 0.95f, 0.008f);
                lines[i + 9] = Seg(0.05f, k, 0.95f, k, 0.008f);
            }
            c.Fill(Inter(Union(lines), Circle(0.5f, 0.5f, 0.42f)), MudLight);
            c.Fill(Ring(0.5f, 0.5f, 0.42f, 0.02f), Mud);
        }

        /// <summary>깃털을 흩뿌리며 메롱하는 거위 (윙크, 혀, 주변 깃털)</summary>
        static void GooseFeatherDrop(IconCanvas c)
        {
            float[] feathers =
            {
                0.12f, 0.80f, 30f, 1.0f, 0.86f, 0.84f, -35f, 0.9f, 0.10f, 0.38f, 60f, 0.8f,
                0.90f, 0.40f, -60f, 1.0f, 0.80f, 0.12f, -20f, 0.8f, 0.20f, 0.10f, 25f, 0.9f,
            };
            for (int i = 0; i < feathers.Length; i += 4)
                c.Outlined(Ellipse(feathers[i], feathers[i + 1], 0.035f * feathers[i + 3], 0.085f * feathers[i + 3], feathers[i + 2]), White, 0.012f);
            GooseHead(c);
            c.Fill(Inter(Ring(0.38f, 0.64f, 0.055f, 0.016f), Half(0f, 1f, 0.65f)), Ink);
            c.Outlined(Circle(0.62f, 0.67f, 0.06f), White, 0.018f);
            c.Fill(Circle(0.63f, 0.67f, 0.026f), Ink);
            c.Outlined(Ellipse(0.5f, 0.48f, 0.14f, 0.06f), Orange, 0.022f);
            c.Outlined(Box(0.56f, 0.40f, 0.045f, 0.06f, 0.04f), Tongue, 0.016f);
            c.Fill(Seg(0.56f, 0.42f, 0.56f, 0.37f, 0.006f), Hex(0xc8506a));
        }

        static void Gear(IconCanvas c)
        {
            var parts = new Sdf[5];
            parts[0] = Circle(0.5f, 0.5f, 0.30f);
            for (int i = 0; i < 4; i++) parts[i + 1] = Box(0.5f, 0.5f, 0.075f, 0.40f, 0.02f, i * 45f);
            c.Outlined(Sub(Union(parts), Circle(0.5f, 0.5f, 0.12f)), GearGrey);
        }

        static void Speaker(IconCanvas c, bool muted)
        {
            c.Outlined(Union(Box(0.24f, 0.5f, 0.09f, 0.12f, 0.02f), Poly(0.24f, 0.62f, 0.24f, 0.38f, 0.52f, 0.16f, 0.52f, 0.84f)), White);
            if (muted)
            {
                c.Outlined(Union(Seg(0.62f, 0.36f, 0.86f, 0.64f, 0.045f), Seg(0.62f, 0.64f, 0.86f, 0.36f, 0.045f)), Red, 0.025f);
            }
            else
            {
                c.Fill(Inter(Ring(0.56f, 0.5f, 0.16f, 0.035f), Half(1f, 0f, 0.64f)), White);
                c.Fill(Inter(Ring(0.56f, 0.5f, 0.28f, 0.035f), Half(1f, 0f, 0.64f)), White);
            }
        }

        static void Restart(IconCanvas c)
        {
            var arc = Sub(Ring(0.5f, 0.48f, 0.28f, 0.07f), Inter(Half(1f, 0f, 0.5f), Half(0f, 1f, 0.48f)));
            var head = Poly(0.50f, 0.94f, 0.50f, 0.58f, 0.74f, 0.76f);
            c.Outlined(Union(arc, head), White);
        }

        static void Tap(IconCanvas c)
        {
            var ripple = new Color(1f, 1f, 1f, 0.7f);
            c.Fill(Ring(0.42f, 0.78f, 0.12f, 0.016f), ripple);
            c.Fill(Ring(0.42f, 0.78f, 0.2f, 0.016f), ripple);
            var hand = Union(Seg(0.42f, 0.45f, 0.42f, 0.78f, 0.075f), Box(0.52f, 0.30f, 0.19f, 0.2f, 0.09f),
                Seg(0.58f, 0.40f, 0.58f, 0.56f, 0.065f), Seg(0.70f, 0.38f, 0.70f, 0.50f, 0.06f));
            c.Outlined(hand, Skin);
        }

        // ---------------------------------------------------------------- 도형

        static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);

        static Sdf Circle(float cx, float cy, float r) =>
            (u, v) => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r;

        static Sdf Ring(float cx, float cy, float r, float t) =>
            (u, v) => Mathf.Abs(Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r) - t;

        static Sdf Ellipse(float cx, float cy, float rx, float ry, float angle = 0f)
        {
            float a = angle * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float m = Mathf.Min(rx, ry);
            return (u, v) =>
            {
                float x = (u - cx) * ca + (v - cy) * sa;
                float y = -(u - cx) * sa + (v - cy) * ca;
                float k = Mathf.Sqrt((x / rx) * (x / rx) + (y / ry) * (y / ry));
                return (k - 1f) * m;
            };
        }

        static Sdf Seg(float ax, float ay, float bx, float by, float r)
        {
            float dx = bx - ax, dy = by - ay;
            float len2 = dx * dx + dy * dy;
            return (u, v) =>
            {
                float px = u - ax, py = v - ay;
                float h = Mathf.Clamp01((px * dx + py * dy) / len2);
                float ex = px - dx * h, ey = py - dy * h;
                return Mathf.Sqrt(ex * ex + ey * ey) - r;
            };
        }

        static Sdf Box(float cx, float cy, float hx, float hy, float round = 0f, float angle = 0f)
        {
            float a = angle * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            return (u, v) =>
            {
                float x = (u - cx) * ca + (v - cy) * sa;
                float y = -(u - cx) * sa + (v - cy) * ca;
                float qx = Mathf.Abs(x) - hx + round;
                float qy = Mathf.Abs(y) - hy + round;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - round;
            };
        }

        /// <summary>다각형. 좌표를 x0, y0, x1, y1, … 순서로 넘긴다.</summary>
        static Sdf Poly(params float[] xy)
        {
            int n = xy.Length / 2;
            return (u, v) =>
            {
                float best = float.MaxValue;
                bool inside = false;
                for (int i = 0; i < n; i++)
                {
                    float ax = xy[i * 2], ay = xy[i * 2 + 1];
                    int j = (i + 1) % n;
                    float bx = xy[j * 2], by = xy[j * 2 + 1];
                    float dx = bx - ax, dy = by - ay;
                    float px = u - ax, py = v - ay;
                    float h = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
                    float ex = px - dx * h, ey = py - dy * h;
                    float d2 = ex * ex + ey * ey;
                    if (d2 < best) best = d2;
                    if ((ay > v) != (by > v) && u < dx * (v - ay) / (dy + 1e-12f) + ax) inside = !inside;
                }
                float d = Mathf.Sqrt(best);
                return inside ? -d : d;
            };
        }

        static Sdf Star(float cx, float cy, float r1, float r2)
        {
            var pts = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? r1 : r2;
                pts[i * 2] = cx + Mathf.Cos(a) * r;
                pts[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            return Poly(pts);
        }

        /// <summary>nx*u + ny*v &gt; c 쪽이 안쪽인 반평면.</summary>
        static Sdf Half(float nx, float ny, float c)
        {
            float len = Mathf.Sqrt(nx * nx + ny * ny);
            return (u, v) => (c - (nx * u + ny * v)) / len;
        }

        static Sdf Union(params Sdf[] shapes) => (u, v) =>
        {
            float d = float.MaxValue;
            for (int i = 0; i < shapes.Length; i++) d = Mathf.Min(d, shapes[i](u, v));
            return d;
        };

        static Sdf Inter(Sdf a, Sdf b) => (u, v) => Mathf.Max(a(u, v), b(u, v));
        static Sdf Sub(Sdf a, Sdf b) => (u, v) => Mathf.Max(a(u, v), -b(u, v));

        // ---------------------------------------------------------------- 캔버스

        class IconCanvas
        {
            readonly int size;
            readonly Color[] px; // 미리 곱한 알파(premultiplied)

            public IconCanvas(int size)
            {
                this.size = size;
                px = new Color[size * size];
            }

            public void Fill(Sdf d, Color col)
            {
                float inv = 1f / size;
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) * inv;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) * inv;
                        float cov = 0.5f - d(u, v) * size;
                        if (cov <= 0f) continue;
                        if (cov > 1f) cov = 1f;
                        float a = cov * col.a;
                        int i = y * size + x;
                        Color p = px[i];
                        p.r = p.r * (1f - a) + col.r * a;
                        p.g = p.g * (1f - a) + col.g * a;
                        p.b = p.b * (1f - a) + col.b * a;
                        p.a = p.a * (1f - a) + a;
                        px[i] = p;
                    }
                }
            }

            /// <summary>진한 테두리를 두른 채로 칠한다.</summary>
            public void Outlined(Sdf d, Color col, float width = 0.03f)
            {
                Fill((u, v) => d(u, v) - width, Ink);
                Fill(d, col);
            }

            public Sprite ToSprite(string name)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                var outPx = new Color32[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    Color p = px[i];
                    if (p.a > 0.0001f)
                    {
                        p.r /= p.a;
                        p.g /= p.a;
                        p.b /= p.a;
                    }
                    outPx[i] = p;
                }
                tex.SetPixels32(outPx);
                tex.Apply(false, true);
                var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = name;
                return sprite;
            }
        }
    }
}
