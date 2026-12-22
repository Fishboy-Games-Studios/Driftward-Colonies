/*
╔═ Icons.cs ════════════════════════════════════════════════════════════════════════════
║  ui · icons
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Icons     static class
║      Painter   nested class
║      Sdf       delegate
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit.IconImage, the panels, MinigameRunner, StargazingMinigame
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
// check:allow-file named-numbers icon outline coordinates, in 0..1 icon units
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.UI
{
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
        private const int StarPointCount = 5;
        private const int SparklePointCount = 4;

        private static readonly Dictionary<(Icon, bool), Sprite> Cache = new Dictionary<(Icon, bool), Sprite>();

        // check:allow one-thing mono is part of the cache key; the ternary only names it
        /*
        ┌─ Icons ─────────────────────────────────────────
        │  draws an icon once, then serves it from the cache
        ├─ in ────────────────────────────────────────────
        │      icon   Icon
        │      mono   bool   white, for tinting
        */
        public static Sprite Get(Icon icon, bool mono = false)
        {
            if (Cache.TryGetValue((icon, mono), out Sprite sprite) && sprite != null)
            {
                return sprite;
            }

            Painter painter = new Painter(Size, mono);
            Draw(icon, painter);
            sprite = painter.BuildSprite($"Icon_{icon}{(mono ? "_mono" : "")}");
            Cache[(icon, mono)] = sprite;
            return sprite;
        }

        public static Icon For(Economy.ResourceType resource)
        {
            switch (resource)
            {
                case Economy.ResourceType.Sunlight: return Icon.Sunlight;
                case Economy.ResourceType.Water: return Icon.Water;
                case Economy.ResourceType.Harvest: return Icon.Harvest;
                case Economy.ResourceType.Ore: return Icon.Ore;
                default: return Icon.Colonists;
            }
        }

        // check:allow one-thing one switch mapping building ids to icons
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

        // check:allow one-thing one switch mapping icon families to tints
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

        // check:allow one-thing one switch sending each icon to its drawing
        private static void Draw(Icon icon, Painter painter)
        {
            switch (icon)
            {
                case Icon.Credits: DrawCredits(painter); break;
                case Icon.Crystal: DrawCrystal(painter); break;
                case Icon.Sunlight: DrawSunlight(painter); break;
                case Icon.Water:
                case Icon.Drop: DrawDrop(painter); break;
                case Icon.Harvest:
                case Icon.Leaf: DrawLeaf(painter); break;
                case Icon.Ore:
                case Icon.Quarry: DrawOre(painter); break;
                case Icon.Colonists: DrawColonists(painter); break;
                case Icon.Happiness: DrawHappiness(painter); break;
                case Icon.Check: DrawCheck(painter); break;
                case Icon.Lock: DrawLock(painter); break;
                case Icon.Star: DrawStar(painter); break;
                case Icon.Sparkle: DrawSparkle(painter); break;
                case Icon.Flask: DrawFlask(painter); break;
                case Icon.Gift: DrawGift(painter); break;
                case Icon.Gear: DrawGear(painter); break;
                case Icon.Home:
                case Icon.House: DrawHouse(painter); break;
                case Icon.Planet: DrawPlanet(painter); break;
                case Icon.Clock:
                case Icon.Hourglass: DrawClock(painter); break;
                case Icon.Play: DrawPlay(painter); break;
                case Icon.Crown: DrawCrown(painter); break;
                case Icon.Close: DrawClose(painter); break;
                case Icon.Plus: DrawPlus(painter); break;
                case Icon.Minus: DrawMinus(painter); break;
                case Icon.Flower: DrawFlower(painter); break;
                case Icon.Meteor: DrawMeteor(painter); break;
                case Icon.Ice: DrawIce(painter); break;
                case Icon.Pod: DrawPod(painter); break;
                case Icon.Dome: DrawDome(painter); break;
                case Icon.Flame: DrawFlame(painter); break;
                case Icon.Crate: DrawCrate(painter); break;
                case Icon.Tower:
                case Icon.Mist: DrawTower(painter); break;
                case Icon.Tree: DrawTree(painter); break;
                case Icon.Lodge: DrawLodge(painter); break;
                case Icon.Cup: DrawCup(painter); break;
                case Icon.Spire: DrawSpire(painter); break;
                case Icon.Balloon: DrawBalloon(painter); break;
                case Icon.Flag: DrawFlag(painter); break;
            }
        }

        private static void DrawCredits(Painter painter)
        {
            painter.DrawCircle(.5f, .5f, .42f, GoldDark);
            painter.DrawCircle(.5f, .53f, .36f, Gold);
            painter.DrawDetail(Star(.5f, .53f, .17f, .45f), GoldDark);
        }

        private static void DrawCrystal(Painter painter)
        {
            painter.DrawPolygon(Theme.Sky, .5f, .94f, .86f, .62f, .5f, .06f, .14f, .62f);
            painter.DrawDetail(Shape.MakePolygon(.5f, .94f, .86f, .62f, .5f, .52f, .14f, .62f), Theme.Hex("#c9ecfb"));
            painter.DrawDetail(Shape.MakePolygon(.5f, .52f, .86f, .62f, .5f, .06f), SkyDark);
        }

        private static void DrawSunlight(Painter painter)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                painter.DrawCapsule(.5f + Mathf.Cos(angle) * .33f, .5f + Mathf.Sin(angle) * .33f, .5f + Mathf.Cos(angle) * .44f, .5f + Mathf.Sin(angle) * .44f, .045f, GoldDark);
            }

            painter.DrawCircle(.5f, .5f, .25f, Gold);
            painter.DrawDetail(Shape.MakeCircle(.43f, .57f, .07f), Theme.Hex("#fff0c9"));
        }

        private static void DrawDrop(Painter painter)
        {
            painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .37f, .27f), Shape.MakePolygon(.5f, .93f, .25f, .45f, .75f, .45f), .06f), Theme.Sky);
            painter.DrawDetail(Shape.MakeCapsule(.38f, .42f, .40f, .30f, .045f), Theme.Hex("#e4f6ff"));
        }

        private static void DrawLeaf(Painter painter)
        {
            // A plump leaf on the diagonal, with a stem and a midrib.
            painter.DrawCapsule(.24f, .24f, .12f, .1f, .04f, MintDark);
            painter.DrawShape(Shape.MakeIntersection(Shape.MakeCircle(.22f, .80f, .6f), Shape.MakeCircle(.80f, .22f, .6f)), Theme.Mint);
            painter.DrawDetail(Shape.MakeCapsule(.27f, .27f, .7f, .7f, .025f), MintDark);
            painter.DrawDetail(Shape.MakeCapsule(.45f, .45f, .36f, .6f, .02f), MintDark);
            painter.DrawDetail(Shape.MakeCapsule(.58f, .58f, .7f, .44f, .02f), MintDark);
        }

        private static void DrawOre(Painter painter)
        {
            painter.DrawPolygon(Theme.Clay, .18f, .32f, .38f, .14f, .78f, .18f, .88f, .48f, .68f, .80f, .32f, .76f, .12f, .52f);
            painter.DrawDetail(Shape.MakePolygon(.32f, .76f, .68f, .80f, .56f, .52f, .30f, .54f), Theme.Hex("#ecd3bb"));
            painter.DrawDetail(Shape.MakePolygon(.56f, .52f, .88f, .48f, .78f, .18f), Theme.Hex("#b08e70"));
        }

        private static void DrawColonists(Painter painter)
        {
            painter.DrawCircle(.5f, .70f, .17f, Theme.Hex("#ffc9a8"));
            painter.DrawBox(.5f, .26f, .29f, .2f, .17f, Theme.Coral);
        }

        private static void DrawHappiness(Painter painter)
        {
            painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeUnion(Shape.MakeCircle(.33f, .62f, .21f), Shape.MakeCircle(.67f, .62f, .21f)),
                Shape.MakePolygon(.14f, .55f, .86f, .55f, .5f, .13f), .04f), Theme.Coral);
            painter.DrawDetail(Shape.MakeCircle(.32f, .68f, .07f), Theme.Hex("#ffd2c4"));
        }

        private static void DrawCheck(Painter painter)
        {
            painter.DrawCircle(.5f, .5f, .44f, Theme.Mint);
            painter.DrawDetail(Shape.MakeUnion(Shape.MakeCapsule(.29f, .52f, .44f, .36f, .065f), Shape.MakeCapsule(.44f, .36f, .73f, .66f, .065f)), Theme.NightDeep);
        }

        private static void DrawLock(Painter painter)
        {
            painter.DrawShape(Shape.MakeIntersection(Shape.MakeRing(.5f, .6f, .19f, .055f), Shape.MakeBox(.5f, .8f, .4f, .2f, 0)), Theme.SoftText);
            painter.DrawCapsule(.31f, .6f, .31f, .5f, .055f, Theme.SoftText);
            painter.DrawCapsule(.69f, .6f, .69f, .5f, .055f, Theme.SoftText);
            painter.DrawBox(.5f, .32f, .3f, .22f, .07f, Theme.SoftText);
            painter.DrawDetail(Shape.MakeCapsule(.5f, .36f, .5f, .26f, .045f), Theme.Line);
        }

        private static void DrawStar(Painter painter)
        {
            painter.DrawShape(Star(.5f, .48f, .44f, .45f), Gold);
            painter.DrawDetail(Star(.5f, .48f, .2f, .45f), Theme.Hex("#ffe7b0"));
        }

        private static void DrawSparkle(Painter painter)
        {
            painter.DrawShape(Star4(.5f, .5f, .42f, .16f), Gold);
            painter.DrawShape(Star4(.8f, .8f, .14f, .05f), Cream);
        }

        private static void DrawFlask(Painter painter)
        {
            painter.DrawBox(.5f, .8f, .1f, .12f, .03f, Theme.SoftText);
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.40f, .72f, .60f, .72f, .86f, .14f, .14f, .14f), .05f), Theme.Hex("#e8f1f1"));
            painter.DrawDetail(Shape.MakeRounded(Shape.MakePolygon(.27f, .42f, .73f, .42f, .84f, .17f, .16f, .17f), .03f), Theme.Violet);
            painter.DrawDetail(Shape.MakeCircle(.42f, .3f, .05f), Cream);
        }

        private static void DrawGift(Painter painter)
        {
            painter.DrawBox(.5f, .36f, .36f, .26f, .05f, Theme.Coral);
            painter.DrawBox(.5f, .62f, .42f, .09f, .04f, CoralDark);
            painter.DrawDetail(Shape.MakeBox(.5f, .45f, .07f, .35f, 0), Gold);
            painter.DrawShape(Shape.MakeRing(.38f, .8f, .1f, .04f), Gold);
            painter.DrawShape(Shape.MakeRing(.62f, .8f, .1f, .04f), Gold);
        }

        private static void DrawGear(Painter painter)
        {
            Sdf teeth = Shape.MakeCircle(.5f, .5f, .3f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                teeth = Shape.MakeUnion(teeth, Shape.MakeCapsule(.5f + Mathf.Cos(angle) * .3f, .5f + Mathf.Sin(angle) * .3f, .5f + Mathf.Cos(angle) * .4f, .5f + Mathf.Sin(angle) * .4f, .07f));
            }

            painter.DrawShape(Shape.MakeDifference(teeth, Shape.MakeCircle(.5f, .5f, .13f)), Theme.SoftText);
        }

        private static void DrawHouse(Painter painter)
        {
            painter.DrawBox(.5f, .33f, .3f, .23f, .04f, Cream);
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .88f, .9f, .52f, .1f, .52f), .04f), Theme.Coral);
            painter.DrawDetail(Shape.MakeBox(.5f, .22f, .08f, .12f, .03f), Wood);
        }

        private static void DrawPlanet(Painter painter)
        {
            // A round planet with a thin tilted ring; the ring's back half hides behind it.
            painter.DrawCircle(.5f, .5f, .31f, Theme.Mint);
            painter.DrawDetail(Shape.MakeCircle(.40f, .60f, .075f), Theme.Hex("#c4f3df"));
            painter.DrawDetail(Shape.MakeCircle(.60f, .40f, .05f), MintDark);
            painter.DrawShape(Shape.MakeDifference(Shape.MakeEllipseOutline(.5f, .5f, .47f, .12f, .028f, 18f),
                Shape.MakeIntersection(Shape.MakeCircle(.5f, .5f, .335f), Shape.MakeHalfPlaneAbove(.5f, .5f, 18f))), Theme.Sun);
        }

        private static void DrawClock(Painter painter)
        {
            painter.DrawCircle(.5f, .5f, .42f, Theme.Violet);
            painter.DrawCircle(.5f, .5f, .33f, Cream);
            painter.DrawDetail(Shape.MakeUnion(Shape.MakeCapsule(.5f, .5f, .5f, .74f, .04f), Shape.MakeCapsule(.5f, .5f, .67f, .42f, .04f)), Theme.NightDeep);
        }

        private static void DrawPlay(Painter painter)
        {
            painter.DrawBox(.5f, .5f, .42f, .32f, .1f, Theme.Sky);
            painter.DrawDetail(Shape.MakeRounded(Shape.MakePolygon(.42f, .66f, .66f, .5f, .42f, .34f), .03f), Cream);
        }

        private static void DrawCrown(Painter painter)
        {
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.14f, .72f, .32f, .46f, .5f, .8f, .68f, .46f, .86f, .72f, .80f, .22f, .20f, .22f), .03f), Gold);
            painter.DrawDetail(Shape.MakeBox(.5f, .29f, .3f, .04f, .02f), GoldDark);
        }

        private static void DrawClose(Painter painter)
        {
            painter.DrawShape(Shape.MakeUnion(Shape.MakeCapsule(.28f, .28f, .72f, .72f, .07f), Shape.MakeCapsule(.28f, .72f, .72f, .28f, .07f)), Cream);
        }

        private static void DrawPlus(Painter painter)
        {
            painter.DrawShape(Shape.MakeUnion(Shape.MakeCapsule(.24f, .5f, .76f, .5f, .07f), Shape.MakeCapsule(.5f, .24f, .5f, .76f, .07f)), Cream);
        }

        private static void DrawMinus(Painter painter)
        {
            painter.DrawCapsule(.24f, .5f, .76f, .5f, .07f, Cream);
        }

        private static void DrawFlower(Painter painter)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
                painter.DrawCircle(.5f + Mathf.Cos(angle) * .22f, .55f + Mathf.Sin(angle) * .22f, .16f, Theme.Hex("#ffb3c7"));
            }

            painter.DrawCircle(.5f, .55f, .13f, Gold);
        }

        private static void DrawMeteor(Painter painter)
        {
            // A rock with a fiery tail streaming up and to the right.
            painter.DrawCapsule(.86f, .86f, .44f, .44f, .15f, Theme.WithAlpha(Gold, .55f));
            painter.DrawCapsule(.78f, .78f, .42f, .42f, .09f, Theme.Coral);
            painter.DrawCircle(.38f, .38f, .25f, Theme.Hex("#b98a6e"));
            painter.DrawDetail(Shape.MakeCircle(.31f, .44f, .07f), Theme.Hex("#8d6550"));
            painter.DrawDetail(Shape.MakeCircle(.45f, .29f, .05f), Theme.Hex("#8d6550"));
        }

        private static void DrawIce(Painter painter)
        {
            painter.DrawPolygon(Theme.Hex("#d7f1ff"), .5f, .94f, .78f, .62f, .66f, .08f, .34f, .08f, .22f, .62f);
            painter.DrawDetail(Shape.MakePolygon(.5f, .94f, .66f, .08f, .5f, .5f), Theme.Sky);
        }

        private static void DrawPod(Painter painter)
        {
            painter.DrawBox(.5f, .45f, .3f, .3f, .28f, Cream);
            painter.DrawCircle(.5f, .5f, .13f, Theme.Sky);
            painter.DrawBox(.5f, .14f, .38f, .05f, .05f, Stone);
            painter.DrawCapsule(.5f, .76f, .5f, .9f, .03f, Stone);
        }

        private static void DrawDome(Painter painter)
        {
            painter.DrawShape(Shape.MakeIntersection(Shape.MakeCircle(.5f, .3f, .38f), Shape.MakeHalfPlaneAbove(.5f, .3f, 0f)), Theme.WithAlpha(Theme.Sky, .9f));
            painter.DrawDetail(Shape.MakeLeaf(.4f, .42f, .12f), Theme.Mint);
            painter.DrawDetail(Shape.MakeLeaf(.6f, .38f, .1f), MintDark);
            painter.DrawBox(.5f, .24f, .42f, .06f, .05f, Stone);
        }

        private static void DrawFlame(Painter painter)
        {
            painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .36f, .26f), Shape.MakePolygon(.5f, .94f, .27f, .42f, .73f, .42f), .05f), Theme.Coral);
            painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .32f, .14f), Shape.MakePolygon(.5f, .64f, .38f, .34f, .62f, .34f), .03f), Gold);
            painter.DrawCapsule(.24f, .1f, .76f, .1f, .04f, Wood);
        }

        private static void DrawCrate(Painter painter)
        {
            painter.DrawBox(.5f, .42f, .34f, .3f, .05f, Wood);
            painter.DrawDetail(Shape.MakeUnion(Shape.MakeBox(.5f, .42f, .34f, .04f, 0), Shape.MakeBox(.5f, .42f, .04f, .3f, 0)), Theme.Hex("#8a5a3c"));
            painter.DrawCircle(.76f, .76f, .13f, Gold);
        }

        private static void DrawTower(Painter painter)
        {
            painter.DrawBox(.5f, .4f, .13f, .32f, .05f, Stone);
            painter.DrawBox(.5f, .74f, .2f, .06f, .04f, Theme.SoftText);
            painter.DrawCircle(.28f, .82f, .11f, Cream);
            painter.DrawCircle(.42f, .88f, .1f, Cream);
            painter.DrawCircle(.72f, .8f, .12f, Cream);
            painter.DrawBox(.5f, .1f, .32f, .04f, .03f, Stone);
        }

        private static void DrawTree(Painter painter)
        {
            painter.DrawBox(.5f, .2f, .06f, .16f, .03f, Wood);
            painter.DrawCircle(.5f, .58f, .3f, Theme.Mint);
            painter.DrawDetail(Shape.MakeCircle(.4f, .66f, .08f), Theme.Hex("#c4f3df"));
            painter.DrawCircle(.64f, .5f, .07f, Theme.Coral);
            painter.DrawCircle(.38f, .48f, .06f, Theme.Coral);
        }

        private static void DrawLodge(Painter painter)
        {
            painter.DrawCircle(.5f, .62f, .32f, MintDark);
            painter.DrawBox(.5f, .16f, .05f, .14f, .02f, Wood);
            painter.DrawBox(.5f, .55f, .18f, .12f, .03f, Wood);
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .8f, .74f, .64f, .26f, .64f), .02f), Theme.Coral);
        }

        private static void DrawCup(Painter painter)
        {
            painter.DrawShape(Shape.MakeRing(.74f, .46f, .11f, .04f), Cream);
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.2f, .64f, .74f, .64f, .66f, .22f, .28f, .22f), .05f), Cream);
            painter.DrawDetail(Shape.MakeBox(.47f, .6f, .25f, .04f, .02f), MintDark);
            painter.DrawCapsule(.4f, .78f, .43f, .9f, .025f, Theme.WithAlpha(Cream, .7f));
            painter.DrawCapsule(.54f, .76f, .57f, .88f, .025f, Theme.WithAlpha(Cream, .7f));
        }

        private static void DrawSpire(Painter painter)
        {
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .72f, .66f, .1f, .34f, .1f), .02f), Stone);
            painter.DrawShape(Star4(.5f, .8f, .18f, .06f), Gold);
        }

        private static void DrawBalloon(Painter painter)
        {
            painter.DrawCircle(.5f, .62f, .3f, Theme.Coral);
            painter.DrawDetail(Shape.MakeBox(.5f, .62f, .07f, .3f, 0), Gold);
            painter.DrawCapsule(.38f, .34f, .45f, .2f, .015f, Wood);
            painter.DrawCapsule(.62f, .34f, .55f, .2f, .015f, Wood);
            painter.DrawBox(.5f, .14f, .09f, .07f, .02f, Wood);
        }

        private static void DrawFlag(Painter painter)
        {
            painter.DrawCapsule(.3f, .1f, .3f, .9f, .035f, Wood);
            painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.33f, .88f, .82f, .72f, .33f, .54f), .02f), Theme.Violet);
            painter.DrawDetail(Shape.MakeCircle(.48f, .71f, .05f), Gold);
        }

        private static Sdf Star(float cx, float cy, float radius, float inner) => Shape.MakeStar(cx, cy, radius, inner, StarPointCount);

        private static Sdf Star4(float cx, float cy, float radius, float inner) => Shape.MakeStar(cx, cy, radius, inner / radius, SparklePointCount);

        // ─── painter ─────────────────────────────────────────────────────

        /*
        ┏━ Painter ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  paints shapes into a texture; mono cuts details out
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      size     int       128
        ┃      isMono   bool
        ┃      px       Color[]   size × size
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      DrawDetail(Sdf, Color)                                 →  void
        ┃      DrawShape(Sdf, Color)                                  →  void
        ┃      DrawCircle(float, float, float, Color)                 →  void
        ┃      DrawBox(float, float, float, float, float, Color)      →  void
        ┃      DrawCapsule(float, float, float, float, float, Color)  →  void
        ┃      BuildSprite(string)                                    →  Sprite
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Icons.Get   one per icon drawn
        */
        private sealed class Painter
        {
            private const float PixelCenterOffset = 0.5f;
            private const float EdgeSoftness = 0.5f;
            private const float MonoCutoutStrength = 0.62f;
            private const float PivotCenter = 0.5f;
            private const float PixelsPerUnit = 100f;

            private readonly int size;
            private readonly bool isMono;
            private readonly Color[] px;

            public Painter(int size, bool mono)
            {
                this.size = size;
                this.isMono = mono;
                px = new Color[size * size];
            }

            public void DrawCircle(float x, float y, float radius, Color color) => DrawShape(Shape.MakeCircle(x, y, radius), color);

            public void DrawBox(float x, float y, float hw, float hh, float cornerRadius, Color color) => DrawShape(Shape.MakeBox(x, y, hw, hh, cornerRadius), color);

            public void DrawCapsule(float ax, float ay, float bx, float by, float radius, Color color) => DrawShape(Shape.MakeCapsule(ax, ay, bx, by, radius), color);

            public void DrawPolygon(Color color, params float[] xy) => DrawShape(Shape.MakePolygon(xy), color);

            public void DrawShape(Sdf shape, Color color)
            {
                if (isMono)
                {
                    DrawLayer(shape, color, DrawMonoPixel);
                }
                else
                {
                    DrawLayer(shape, color, DrawColorPixel);
                }
            }

            /*
            ┌─ Painter ───────────────────────────────────────
            │  paints an inner mark; mono icons cut it out instead
            */
            public void DrawDetail(Sdf shape, Color color)
            {
                if (isMono)
                {
                    DrawLayer(shape, color, ApplyMonoCutout);
                }
                else
                {
                    DrawLayer(shape, color, DrawColorPixel);
                }
            }

            /*
            ┌─ Painter ───────────────────────────────────────
            │  runs the blend on every pixel the shape covers
            ├─ in ────────────────────────────────────────────
            │      shape   Sdf
            │      color   Color
            │      blend   Action<int, Color, float>   pixel index, color, cover 0..1
            */
            private void DrawLayer(Sdf shape, Color color, Action<int, Color, float> blend)
            {
                float aa = 1f / size;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float distance = shape((x + PixelCenterOffset) / size, (y + PixelCenterOffset) / size);
                        float cover = Mathf.Clamp01(EdgeSoftness - distance / aa);
                        if (cover <= 0)
                        {
                            continue;
                        }

                        blend(y * size + x, color, cover);
                    }
                }
            }

            private void DrawColorPixel(int i, Color color, float cover)
            {
                Color destination = px[i];
                float sa = cover * color.a;
                float outA = sa + destination.a * (1 - sa);
                Color rgb = outA > 0 ? (color * sa + destination * destination.a * (1 - sa)) / outA : color;
                px[i] = new Color(rgb.r, rgb.g, rgb.b, outA);
            }

            private void DrawMonoPixel(int i, Color color, float cover)
            {
                Color destination = px[i];
                float alpha = cover * color.a;
                px[i] = new Color(1, 1, 1, alpha + destination.a * (1 - alpha));
            }

            private void ApplyMonoCutout(int i, Color color, float cover)
            {
                Color destination = px[i];
                destination.a *= 1f - MonoCutoutStrength * cover;
                px[i] = destination;
            }

            public Sprite BuildSprite(string name)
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
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(PivotCenter, PivotCenter), PixelsPerUnit);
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
}
