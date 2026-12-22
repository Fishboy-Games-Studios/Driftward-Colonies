/*
╔═ Icons.cs ════════════════════════════════════════════════════════════════════════════
║  ui · icons
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Icon      enum
║      Icons     static class
║      Painter   class
║      Shape     static class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      every panel, through UiKit.IconImage
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Icon ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names every small picture the UI uses
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Credits … Happiness         money, resources, people
    ┃      Check … Hourglass           UI marks and tabs
    ┃      Flower, Meteor, Ice, Drop   minigames
    ┃      Pod … Mist                  buildings
    */
    public enum Icon
    {
        Credits, Crystal, Sunlight, Water, Harvest, Ore, Colonists, Happiness,
        Check, Lock, Star, Flask, Gift, Gear, Home, Planet, Clock, Play, Crown, Sparkle, Close, Plus, Minus, Hourglass,
        Flower, Meteor, Ice, Drop,
        Pod, Dome, House, Flame, Crate, Tower, Tree, Cup, Spire, Balloon, Flag, Quarry, Leaf, Lodge, Mist,
    }

    /*
    ┏━ Icons ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  draws every icon in code from shapes, cached as sprites
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Size    const int                          128 px
    ┃      Cache   Dictionary<(Icon, bool), Sprite>   one per icon and mono
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Get(Icon, bool)        →  Sprite
    ┃      For(ResourceType)      →  Icon
    ┃      ForBuilding(string)    →  Icon, House if unknown
    ┃      BuildingTint(string)   →  Color
    ┃      ForMinigame(string)    →  Icon
    */
    public static class Icons
    {
        private const int Size = 128;

        private static readonly Dictionary<(Icon, bool), Sprite> Cache = new Dictionary<(Icon, bool), Sprite>();

        /*
        ┌─ Icons ─────────────────────────────────────────
        │  draws an icon once, then serves it from the cache
        ├─ in ────────────────────────────────────────────
        │      icon   Icon
        │      mono   bool   white, for tinting
        */
        public static Sprite Get(Icon icon, bool mono = false)
        {
            if (Cache.TryGetValue((icon, mono), out Sprite s) && s != null)
            {
                return s;
            }

            Painter p = new Painter(Size, mono);
            Draw(icon, p);
            s = p.ToSprite($"Icon_{icon}{(mono ? "_mono" : "")}");
            Cache[(icon, mono)] = s;
            return s;
        }

        public static Icon For(Economy.ResourceType r)
        {
            switch (r)
            {
                case Economy.ResourceType.Sunlight: return Icon.Sunlight;
                case Economy.ResourceType.Water: return Icon.Water;
                case Economy.ResourceType.Harvest: return Icon.Harvest;
                case Economy.ResourceType.Ore: return Icon.Ore;
                default: return Icon.Colonists;
            }
        }

        public static Icon ForBuilding(string id)
        {
            switch (id)
            {
                case "landing_pod": return Icon.Pod;
                case "sun_catcher": return Icon.Sunlight;
                case "dew_collector": return Icon.Drop;
                case "garden_dome": return Icon.Dome;
                case "cozy_home": return Icon.House;
                case "campfire": return Icon.Flame;
                case "pebble_quarry": return Icon.Quarry;
                case "trading_post": return Icon.Crate;
                case "mist_tower": return Icon.Mist;
                case "orchard_terrace": return Icon.Tree;
                case "treetop_lodge": return Icon.Lodge;
                case "tea_house": return Icon.Cup;
                case "sun_spire": return Icon.Spire;
                case "sky_market": return Icon.Balloon;
                case "festival_green": return Icon.Flag;
                case "warm_lantern": return Icon.Flame;
                case "shade_sail": return Icon.Drop;
                case "fishing_pier": return Icon.Harvest;
                default: return Icon.House;
            }
        }

        public static Color BuildingTint(string id)
        {
            switch (ForBuilding(id))
            {
                case Icon.Sunlight: case Icon.Spire: case Icon.Flame: case Icon.Crate: return Theme.Sun;
                case Icon.Drop: case Icon.Mist: case Icon.Balloon: return Theme.Sky;
                case Icon.Dome: case Icon.Tree: case Icon.Lodge: case Icon.Cup: case Icon.Harvest: return Theme.Mint;
                case Icon.Quarry: return Theme.Clay;
                case Icon.Flag: return Theme.Violet;
                default: return Theme.Coral;
            }
        }

        public static Icon ForMinigame(string id)
        {
            switch (id)
            {
                case "pipe_leak": return Icon.Drop;
                case "meteor_shower": return Icon.Meteor;
                case "solar_flare": return Icon.Sunlight;
                case "greenhouse_bloom": return Icon.Flower;
                case "ice_vein": return Icon.Ice;
                case "stargazing": return Icon.Star;
                default: return Icon.Sparkle;
            }
        }

        // ─── the drawings, 0..1, y up ────────────────────────────────────

        private static readonly Color Gold = Theme.Sun;
        private static readonly Color GoldDark = Theme.Hex("#f0a94c");
        private static readonly Color SkyDark = Theme.Hex("#4fa9d8");
        private static readonly Color MintDark = Theme.Hex("#45b98c");
        private static readonly Color CoralDark = Theme.Hex("#e46a4c");
        private static readonly Color VioletDark = Theme.Hex("#9483e8");
        private static readonly Color Cream = Theme.Cream;
        private static readonly Color Wood = Theme.Hex("#b07a55");
        private static readonly Color Stone = Theme.Hex("#9fb3b5");

        private static void Draw(Icon icon, Painter p)
        {
            switch (icon)
            {
                case Icon.Credits:
                    p.Circle(.5f, .5f, .42f, GoldDark);
                    p.Circle(.5f, .53f, .36f, Gold);
                    p.Detail(Star(.5f, .53f, .17f, .45f), GoldDark);
                    break;
                case Icon.Crystal:
                    p.Poly(Theme.Sky, .5f, .94f, .86f, .62f, .5f, .06f, .14f, .62f);
                    p.Detail(Shape.Poly(.5f, .94f, .86f, .62f, .5f, .52f, .14f, .62f), Theme.Hex("#c9ecfb"));
                    p.Detail(Shape.Poly(.5f, .52f, .86f, .62f, .5f, .06f), SkyDark);
                    break;
                case Icon.Sunlight:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        p.Capsule(.5f + Mathf.Cos(a) * .33f, .5f + Mathf.Sin(a) * .33f, .5f + Mathf.Cos(a) * .44f, .5f + Mathf.Sin(a) * .44f, .045f, GoldDark);
                    }

                    p.Circle(.5f, .5f, .25f, Gold);
                    p.Detail(Shape.Circle(.43f, .57f, .07f), Theme.Hex("#fff0c9"));
                    break;
                case Icon.Water:
                case Icon.Drop:
                    p.Fill(Shape.SmoothUnion(Shape.Circle(.5f, .37f, .27f), Shape.Poly(.5f, .93f, .25f, .45f, .75f, .45f), .06f), Theme.Sky);
                    p.Detail(Shape.Capsule(.38f, .42f, .40f, .30f, .045f), Theme.Hex("#e4f6ff"));
                    break;
                case Icon.Harvest:
                case Icon.Leaf:
                    // A plump leaf on the diagonal, with a stem and a midrib.
                    p.Capsule(.24f, .24f, .12f, .1f, .04f, MintDark);
                    p.Fill(Shape.Intersect(Shape.Circle(.22f, .80f, .6f), Shape.Circle(.80f, .22f, .6f)), Theme.Mint);
                    p.Detail(Shape.Capsule(.27f, .27f, .7f, .7f, .025f), MintDark);
                    p.Detail(Shape.Capsule(.45f, .45f, .36f, .6f, .02f), MintDark);
                    p.Detail(Shape.Capsule(.58f, .58f, .7f, .44f, .02f), MintDark);
                    break;
                case Icon.Ore:
                case Icon.Quarry:
                    p.Poly(Theme.Clay, .18f, .32f, .38f, .14f, .78f, .18f, .88f, .48f, .68f, .80f, .32f, .76f, .12f, .52f);
                    p.Detail(Shape.Poly(.32f, .76f, .68f, .80f, .56f, .52f, .30f, .54f), Theme.Hex("#ecd3bb"));
                    p.Detail(Shape.Poly(.56f, .52f, .88f, .48f, .78f, .18f), Theme.Hex("#b08e70"));
                    break;
                case Icon.Colonists:
                    p.Circle(.5f, .70f, .17f, Theme.Hex("#ffc9a8"));
                    p.Box(.5f, .26f, .29f, .2f, .17f, Theme.Coral);
                    break;
                case Icon.Happiness:
                    p.Fill(Shape.SmoothUnion(Shape.Union(Shape.Circle(.33f, .62f, .21f), Shape.Circle(.67f, .62f, .21f)),
                        Shape.Poly(.14f, .55f, .86f, .55f, .5f, .13f), .04f), Theme.Coral);
                    p.Detail(Shape.Circle(.32f, .68f, .07f), Theme.Hex("#ffd2c4"));
                    break;
                case Icon.Check:
                    p.Circle(.5f, .5f, .44f, Theme.Mint);
                    p.Detail(Shape.Union(Shape.Capsule(.29f, .52f, .44f, .36f, .065f), Shape.Capsule(.44f, .36f, .73f, .66f, .065f)), Theme.NightDeep);
                    break;
                case Icon.Lock:
                    p.Fill(Shape.Intersect(Shape.Annulus(.5f, .6f, .19f, .055f), Shape.Box(.5f, .8f, .4f, .2f, 0)), Theme.SoftText);
                    p.Capsule(.31f, .6f, .31f, .5f, .055f, Theme.SoftText);
                    p.Capsule(.69f, .6f, .69f, .5f, .055f, Theme.SoftText);
                    p.Box(.5f, .32f, .3f, .22f, .07f, Theme.SoftText);
                    p.Detail(Shape.Capsule(.5f, .36f, .5f, .26f, .045f), Theme.Line);
                    break;
                case Icon.Star:
                    p.Fill(Star(.5f, .48f, .44f, .45f), Gold);
                    p.Detail(Star(.5f, .48f, .2f, .45f), Theme.Hex("#ffe7b0"));
                    break;
                case Icon.Sparkle:
                    p.Fill(Star4(.5f, .5f, .42f, .16f), Gold);
                    p.Fill(Star4(.8f, .8f, .14f, .05f), Cream);
                    break;
                case Icon.Flask:
                    p.Box(.5f, .8f, .1f, .12f, .03f, Theme.SoftText);
                    p.Fill(Shape.Rounded(Shape.Poly(.40f, .72f, .60f, .72f, .86f, .14f, .14f, .14f), .05f), Theme.Hex("#e8f1f1"));
                    p.Detail(Shape.Rounded(Shape.Poly(.27f, .42f, .73f, .42f, .84f, .17f, .16f, .17f), .03f), Theme.Violet);
                    p.Detail(Shape.Circle(.42f, .3f, .05f), Cream);
                    break;
                case Icon.Gift:
                    p.Box(.5f, .36f, .36f, .26f, .05f, Theme.Coral);
                    p.Box(.5f, .62f, .42f, .09f, .04f, CoralDark);
                    p.Detail(Shape.Box(.5f, .45f, .07f, .35f, 0), Gold);
                    p.Fill(Shape.Annulus(.38f, .8f, .1f, .04f), Gold);
                    p.Fill(Shape.Annulus(.62f, .8f, .1f, .04f), Gold);
                    break;
                case Icon.Gear:
                {
                    Sdf teeth = Shape.Circle(.5f, .5f, .3f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        teeth = Shape.Union(teeth, Shape.Capsule(.5f + Mathf.Cos(a) * .3f, .5f + Mathf.Sin(a) * .3f, .5f + Mathf.Cos(a) * .4f, .5f + Mathf.Sin(a) * .4f, .07f));
                    }

                    p.Fill(Shape.Subtract(teeth, Shape.Circle(.5f, .5f, .13f)), Theme.SoftText);
                    break;
                }

                case Icon.Home:
                case Icon.House:
                    p.Box(.5f, .33f, .3f, .23f, .04f, Cream);
                    p.Fill(Shape.Rounded(Shape.Poly(.5f, .88f, .9f, .52f, .1f, .52f), .04f), Theme.Coral);
                    p.Detail(Shape.Box(.5f, .22f, .08f, .12f, .03f), Wood);
                    break;
                case Icon.Planet:
                    // A round planet with a thin tilted ring; the ring's back half hides behind it.
                    p.Circle(.5f, .5f, .31f, Theme.Mint);
                    p.Detail(Shape.Circle(.40f, .60f, .075f), Theme.Hex("#c4f3df"));
                    p.Detail(Shape.Circle(.60f, .40f, .05f), MintDark);
                    p.Fill(Shape.Subtract(Shape.Ellipse(.5f, .5f, .47f, .12f, .028f, 18f),
                        Shape.Intersect(Shape.Circle(.5f, .5f, .335f), Shape.HalfPlaneAbove(.5f, .5f, 18f))), Theme.Sun);
                    break;
                case Icon.Clock:
                case Icon.Hourglass:
                    p.Circle(.5f, .5f, .42f, Theme.Violet);
                    p.Circle(.5f, .5f, .33f, Cream);
                    p.Detail(Shape.Union(Shape.Capsule(.5f, .5f, .5f, .74f, .04f), Shape.Capsule(.5f, .5f, .67f, .42f, .04f)), Theme.NightDeep);
                    break;
                case Icon.Play:
                    p.Box(.5f, .5f, .42f, .32f, .1f, Theme.Sky);
                    p.Detail(Shape.Rounded(Shape.Poly(.42f, .66f, .66f, .5f, .42f, .34f), .03f), Cream);
                    break;
                case Icon.Crown:
                    p.Fill(Shape.Rounded(Shape.Poly(.14f, .72f, .32f, .46f, .5f, .8f, .68f, .46f, .86f, .72f, .80f, .22f, .20f, .22f), .03f), Gold);
                    p.Detail(Shape.Box(.5f, .29f, .3f, .04f, .02f), GoldDark);
                    break;
                case Icon.Close:
                    p.Fill(Shape.Union(Shape.Capsule(.28f, .28f, .72f, .72f, .07f), Shape.Capsule(.28f, .72f, .72f, .28f, .07f)), Cream);
                    break;
                case Icon.Plus:
                    p.Fill(Shape.Union(Shape.Capsule(.24f, .5f, .76f, .5f, .07f), Shape.Capsule(.5f, .24f, .5f, .76f, .07f)), Cream);
                    break;
                case Icon.Minus:
                    p.Capsule(.24f, .5f, .76f, .5f, .07f, Cream);
                    break;
                case Icon.Flower:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
                        p.Circle(.5f + Mathf.Cos(a) * .22f, .55f + Mathf.Sin(a) * .22f, .16f, Theme.Hex("#ffb3c7"));
                    }

                    p.Circle(.5f, .55f, .13f, Gold);
                    break;
                case Icon.Meteor:
                    // A rock with a fiery tail streaming up and to the right.
                    p.Capsule(.86f, .86f, .44f, .44f, .15f, Theme.WithAlpha(Gold, .55f));
                    p.Capsule(.78f, .78f, .42f, .42f, .09f, Theme.Coral);
                    p.Circle(.38f, .38f, .25f, Theme.Hex("#b98a6e"));
                    p.Detail(Shape.Circle(.31f, .44f, .07f), Theme.Hex("#8d6550"));
                    p.Detail(Shape.Circle(.45f, .29f, .05f), Theme.Hex("#8d6550"));
                    break;
                case Icon.Ice:
                    p.Poly(Theme.Hex("#d7f1ff"), .5f, .94f, .78f, .62f, .66f, .08f, .34f, .08f, .22f, .62f);
                    p.Detail(Shape.Poly(.5f, .94f, .66f, .08f, .5f, .5f), Theme.Sky);
                    break;
                case Icon.Pod:
                    p.Box(.5f, .45f, .3f, .3f, .28f, Cream);
                    p.Circle(.5f, .5f, .13f, Theme.Sky);
                    p.Box(.5f, .14f, .38f, .05f, .05f, Stone);
                    p.Capsule(.5f, .76f, .5f, .9f, .03f, Stone);
                    break;
                case Icon.Dome:
                    p.Fill(Shape.Intersect(Shape.Circle(.5f, .3f, .38f), Shape.HalfPlaneAbove(.5f, .3f, 0f)), Theme.WithAlpha(Theme.Sky, .9f));
                    p.Detail(Shape.Leafy(.4f, .42f, .12f), Theme.Mint);
                    p.Detail(Shape.Leafy(.6f, .38f, .1f), MintDark);
                    p.Box(.5f, .24f, .42f, .06f, .05f, Stone);
                    break;
                case Icon.Flame:
                    p.Fill(Shape.SmoothUnion(Shape.Circle(.5f, .36f, .26f), Shape.Poly(.5f, .94f, .27f, .42f, .73f, .42f), .05f), Theme.Coral);
                    p.Fill(Shape.SmoothUnion(Shape.Circle(.5f, .32f, .14f), Shape.Poly(.5f, .64f, .38f, .34f, .62f, .34f), .03f), Gold);
                    p.Capsule(.24f, .1f, .76f, .1f, .04f, Wood);
                    break;
                case Icon.Crate:
                    p.Box(.5f, .42f, .34f, .3f, .05f, Wood);
                    p.Detail(Shape.Union(Shape.Box(.5f, .42f, .34f, .04f, 0), Shape.Box(.5f, .42f, .04f, .3f, 0)), Theme.Hex("#8a5a3c"));
                    p.Circle(.76f, .76f, .13f, Gold);
                    break;
                case Icon.Tower:
                case Icon.Mist:
                    p.Box(.5f, .4f, .13f, .32f, .05f, Stone);
                    p.Box(.5f, .74f, .2f, .06f, .04f, Theme.SoftText);
                    p.Circle(.28f, .82f, .11f, Cream);
                    p.Circle(.42f, .88f, .1f, Cream);
                    p.Circle(.72f, .8f, .12f, Cream);
                    p.Box(.5f, .1f, .32f, .04f, .03f, Stone);
                    break;
                case Icon.Tree:
                    p.Box(.5f, .2f, .06f, .16f, .03f, Wood);
                    p.Circle(.5f, .58f, .3f, Theme.Mint);
                    p.Detail(Shape.Circle(.4f, .66f, .08f), Theme.Hex("#c4f3df"));
                    p.Circle(.64f, .5f, .07f, Theme.Coral);
                    p.Circle(.38f, .48f, .06f, Theme.Coral);
                    break;
                case Icon.Lodge:
                    p.Circle(.5f, .62f, .32f, MintDark);
                    p.Box(.5f, .16f, .05f, .14f, .02f, Wood);
                    p.Box(.5f, .55f, .18f, .12f, .03f, Wood);
                    p.Fill(Shape.Rounded(Shape.Poly(.5f, .8f, .74f, .64f, .26f, .64f), .02f), Theme.Coral);
                    break;
                case Icon.Cup:
                    p.Fill(Shape.Annulus(.74f, .46f, .11f, .04f), Cream);
                    p.Fill(Shape.Rounded(Shape.Poly(.2f, .64f, .74f, .64f, .66f, .22f, .28f, .22f), .05f), Cream);
                    p.Detail(Shape.Box(.47f, .6f, .25f, .04f, .02f), MintDark);
                    p.Capsule(.4f, .78f, .43f, .9f, .025f, Theme.WithAlpha(Cream, .7f));
                    p.Capsule(.54f, .76f, .57f, .88f, .025f, Theme.WithAlpha(Cream, .7f));
                    break;
                case Icon.Spire:
                    p.Fill(Shape.Rounded(Shape.Poly(.5f, .72f, .66f, .1f, .34f, .1f), .02f), Stone);
                    p.Fill(Star4(.5f, .8f, .18f, .06f), Gold);
                    break;
                case Icon.Balloon:
                    p.Circle(.5f, .62f, .3f, Theme.Coral);
                    p.Detail(Shape.Box(.5f, .62f, .07f, .3f, 0), Gold);
                    p.Capsule(.38f, .34f, .45f, .2f, .015f, Wood);
                    p.Capsule(.62f, .34f, .55f, .2f, .015f, Wood);
                    p.Box(.5f, .14f, .09f, .07f, .02f, Wood);
                    break;
                case Icon.Flag:
                    p.Capsule(.3f, .1f, .3f, .9f, .035f, Wood);
                    p.Fill(Shape.Rounded(Shape.Poly(.33f, .88f, .82f, .72f, .33f, .54f), .02f), Theme.Violet);
                    p.Detail(Shape.Circle(.48f, .71f, .05f), Gold);
                    break;
            }
        }

        private static Sdf Star(float cx, float cy, float r, float inner) => Shape.StarN(cx, cy, r, inner, 5);

        private static Sdf Star4(float cx, float cy, float r, float inner) => Shape.StarN(cx, cy, r, inner / r, 4);

        // ─── painter ─────────────────────────────────────────────────────

        /*
        ┏━ Painter ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  paints shapes into a texture; mono cuts details out
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      size   int   128
        ┃      mono   bool
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Fill(Sdf, Color)     →  void
        ┃      Detail(Sdf, Color)   →  void
        ┃      ToSprite(string)     →  Sprite
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Icons.Get   one per icon drawn
        */
        private sealed class Painter
        {
            private readonly int size;
            private readonly bool mono;
            private readonly Color[] px;

            public Painter(int size, bool mono)
            {
                this.size = size;
                this.mono = mono;
                px = new Color[size * size];
            }

            public void Circle(float x, float y, float r, Color c) => Fill(Shape.Circle(x, y, r), c);

            public void Box(float x, float y, float hw, float hh, float r, Color c) => Fill(Shape.Box(x, y, hw, hh, r), c);

            public void Capsule(float ax, float ay, float bx, float by, float r, Color c) => Fill(Shape.Capsule(ax, ay, bx, by, r), c);

            public void Poly(Color c, params float[] xy) => Fill(Shape.Poly(xy), c);

            public void Fill(Sdf shape, Color c) => Layer(shape, c, false);

            /*
            ┌─ Painter ───────────────────────────────────────
            │  paints an inner mark; mono icons cut it out instead
            */
            public void Detail(Sdf shape, Color c) => Layer(shape, c, true);

            private void Layer(Sdf shape, Color c, bool detail)
            {
                float aa = 1f / size;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = shape((x + 0.5f) / size, (y + 0.5f) / size);
                        float cover = Mathf.Clamp01(0.5f - d / aa);
                        if (cover <= 0)
                        {
                            continue;
                        }

                        int i = y * size + x;
                        Color dst = px[i];
                        if (mono)
                        {
                            if (detail)
                            {
                                dst.a *= 1f - 0.62f * cover;
                                px[i] = dst;
                            }
                            else
                            {
                                float a = cover * c.a;
                                px[i] = new Color(1, 1, 1, a + dst.a * (1 - a));
                            }

                            continue;
                        }

                        float sa = cover * c.a;
                        float outA = sa + dst.a * (1 - sa);
                        Color rgb = outA > 0 ? (c * sa + dst * dst.a * (1 - sa)) / outA : c;
                        px[i] = new Color(rgb.r, rgb.g, rgb.b, outA);
                    }
                }
            }

            public Sprite ToSprite(string name)
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear,
                    hideFlags = HideFlags.DontSave,
                };
                tex.SetPixels(px);
                tex.Apply(true, true);
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }

    /*
    ┏━ Sdf ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  measures signed distance to a shape, negative inside
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      delegate, 0..1 icon units
    */
    public delegate float Sdf(float x, float y);

    /*
    ┏━ Shape ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds signed-distance shapes and combines them
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Circle(float, float, float)              →  Sdf
    ┃      Box(float, float, float, float, float)   →  Sdf
    ┃      Poly(params float[])                     →  Sdf, convex, any winding
    ┃      StarN(float, float, float, float, int)   →  Sdf
    ┃      Union(Sdf, Sdf)                          →  Sdf
    ┃      Subtract(Sdf, Sdf)                       →  Sdf
    */
    public static class Shape
    {
        private static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);

        public static Sdf Circle(float cx, float cy, float r) => (x, y) => Len(x - cx, y - cy) - r;

        public static Sdf Box(float cx, float cy, float hw, float hh, float r) =>
            (x, y) => UiSprites.RoundedBoxDistance(x - cx, y - cy, hw, hh, Mathf.Min(r, Mathf.Min(hw, hh)));

        public static Sdf Capsule(float ax, float ay, float bx, float by, float r) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
            return Len(pax - bax * h, pay - bay * h) - r;
        };

        public static Sdf Annulus(float cx, float cy, float r, float halfWidth) => (x, y) => Mathf.Abs(Len(x - cx, y - cy) - r) - halfWidth;

        /*
        ┌─ Shape ─────────────────────────────────────────
        │  outlines a tilted ellipse; the distance is approximate
        */
        public static Sdf Ellipse(float cx, float cy, float rx, float ry, float halfWidth, float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float u = dx * c + dy * s, v = -dx * s + dy * c;
                float k = Len(u / rx, v / ry);
                // First-order distance: (k - 1) over the gradient's length.
                float g = Len(u / (rx * rx), v / (ry * ry)) / Mathf.Max(k, 1e-4f);
                return Mathf.Abs((k - 1f) / Mathf.Max(g, 1e-4f)) - halfWidth;
            };
        }

        public static Sdf HalfPlaneAbove(float cx, float cy, float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) => -(-(x - cx) * s + (y - cy) * c);
        }

        public static Sdf Poly(params float[] xy)
        {
            int n = xy.Length / 2;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += xy[i * 2] * xy[j * 2 + 1] - xy[j * 2] * xy[i * 2 + 1];
            }

            float sign = area >= 0 ? 1f : -1f;
            return (x, y) =>
            {
                float inside = float.MinValue;
                float nearest = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float ax = xy[i * 2], ay = xy[i * 2 + 1], bx = xy[j * 2], by = xy[j * 2 + 1];
                    float ex = bx - ax, ey = by - ay;
                    float len = Mathf.Max(1e-6f, Len(ex, ey));
                    // Outward distance from this edge's line.
                    inside = Mathf.Max(inside, sign * ((x - ax) * ey - (y - ay) * ex) / len);
                    float h = Mathf.Clamp01(((x - ax) * ex + (y - ay) * ey) / (len * len));
                    nearest = Mathf.Min(nearest, Len(x - ax - ex * h, y - ay - ey * h));
                }

                return inside > 0 ? nearest : inside;
            };
        }

        /*
        ┌─ Shape ─────────────────────────────────────────
        │  makes a star with n points
        ├─ in ────────────────────────────────────────────
        │      cx, cy, r   float   centre and outer radius
        │      inner       float   inner radius as a share of r
        │      n           int     points
        */
        public static Sdf StarN(float cx, float cy, float r, float inner, int n) => (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float a = Mathf.Atan2(dx, dy); // 0 = straight up
            float seg = Mathf.PI * 2 / n;
            float t = Mathf.Repeat(a + seg / 2, seg) - seg / 2; // -seg/2..seg/2, 0 at a point
            float k = Mathf.Abs(t) / (seg / 2); // 0 at a point, 1 between points
            float edge = Mathf.Lerp(r, r * inner, k);
            return (Len(dx, dy) - edge) * Mathf.Lerp(0.55f, 0.9f, k);
        };

        public static Sdf Leafy(float cx, float cy, float r) => Intersect(Circle(cx + r * 0.5f, cy - r * 0.2f, r), Circle(cx - r * 0.5f, cy + r * 0.2f, r));

        public static Sdf Union(Sdf a, Sdf b) => (x, y) => Mathf.Min(a(x, y), b(x, y));

        public static Sdf Intersect(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), b(x, y));

        public static Sdf Subtract(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));

        public static Sdf SmoothUnion(Sdf a, Sdf b, float k) => (x, y) =>
        {
            float da = a(x, y), db = b(x, y);
            float h = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
            return Mathf.Lerp(db, da, h) - k * h * (1 - h);
        };

        public static Sdf Rounded(Sdf a, float r) => (x, y) => a(x, y) - r;
    }
}
