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

        private static void Draw(Icon icon, Painter painter)
        {
            switch (icon)
            {
                case Icon.Credits:
                    painter.DrawCircle(.5f, .5f, .42f, GoldDark);
                    painter.DrawCircle(.5f, .53f, .36f, Gold);
                    painter.DrawDetail(Star(.5f, .53f, .17f, .45f), GoldDark);
                    break;
                case Icon.Crystal:
                    painter.DrawPolygon(Theme.Sky, .5f, .94f, .86f, .62f, .5f, .06f, .14f, .62f);
                    painter.DrawDetail(Shape.MakePolygon(.5f, .94f, .86f, .62f, .5f, .52f, .14f, .62f), Theme.Hex("#c9ecfb"));
                    painter.DrawDetail(Shape.MakePolygon(.5f, .52f, .86f, .62f, .5f, .06f), SkyDark);
                    break;
                case Icon.Sunlight:
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        painter.DrawCapsule(.5f + Mathf.Cos(angle) * .33f, .5f + Mathf.Sin(angle) * .33f, .5f + Mathf.Cos(angle) * .44f, .5f + Mathf.Sin(angle) * .44f, .045f, GoldDark);
                    }

                    painter.DrawCircle(.5f, .5f, .25f, Gold);
                    painter.DrawDetail(Shape.MakeCircle(.43f, .57f, .07f), Theme.Hex("#fff0c9"));
                    break;
                case Icon.Water:
                case Icon.Drop:
                    painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .37f, .27f), Shape.MakePolygon(.5f, .93f, .25f, .45f, .75f, .45f), .06f), Theme.Sky);
                    painter.DrawDetail(Shape.MakeCapsule(.38f, .42f, .40f, .30f, .045f), Theme.Hex("#e4f6ff"));
                    break;
                case Icon.Harvest:
                case Icon.Leaf:
                    // A plump leaf on the diagonal, with a stem and a midrib.
                    painter.DrawCapsule(.24f, .24f, .12f, .1f, .04f, MintDark);
                    painter.DrawShape(Shape.MakeIntersection(Shape.MakeCircle(.22f, .80f, .6f), Shape.MakeCircle(.80f, .22f, .6f)), Theme.Mint);
                    painter.DrawDetail(Shape.MakeCapsule(.27f, .27f, .7f, .7f, .025f), MintDark);
                    painter.DrawDetail(Shape.MakeCapsule(.45f, .45f, .36f, .6f, .02f), MintDark);
                    painter.DrawDetail(Shape.MakeCapsule(.58f, .58f, .7f, .44f, .02f), MintDark);
                    break;
                case Icon.Ore:
                case Icon.Quarry:
                    painter.DrawPolygon(Theme.Clay, .18f, .32f, .38f, .14f, .78f, .18f, .88f, .48f, .68f, .80f, .32f, .76f, .12f, .52f);
                    painter.DrawDetail(Shape.MakePolygon(.32f, .76f, .68f, .80f, .56f, .52f, .30f, .54f), Theme.Hex("#ecd3bb"));
                    painter.DrawDetail(Shape.MakePolygon(.56f, .52f, .88f, .48f, .78f, .18f), Theme.Hex("#b08e70"));
                    break;
                case Icon.Colonists:
                    painter.DrawCircle(.5f, .70f, .17f, Theme.Hex("#ffc9a8"));
                    painter.DrawBox(.5f, .26f, .29f, .2f, .17f, Theme.Coral);
                    break;
                case Icon.Happiness:
                    painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeUnion(Shape.MakeCircle(.33f, .62f, .21f), Shape.MakeCircle(.67f, .62f, .21f)),
                        Shape.MakePolygon(.14f, .55f, .86f, .55f, .5f, .13f), .04f), Theme.Coral);
                    painter.DrawDetail(Shape.MakeCircle(.32f, .68f, .07f), Theme.Hex("#ffd2c4"));
                    break;
                case Icon.Check:
                    painter.DrawCircle(.5f, .5f, .44f, Theme.Mint);
                    painter.DrawDetail(Shape.MakeUnion(Shape.MakeCapsule(.29f, .52f, .44f, .36f, .065f), Shape.MakeCapsule(.44f, .36f, .73f, .66f, .065f)), Theme.NightDeep);
                    break;
                case Icon.Lock:
                    painter.DrawShape(Shape.MakeIntersection(Shape.MakeRing(.5f, .6f, .19f, .055f), Shape.MakeBox(.5f, .8f, .4f, .2f, 0)), Theme.SoftText);
                    painter.DrawCapsule(.31f, .6f, .31f, .5f, .055f, Theme.SoftText);
                    painter.DrawCapsule(.69f, .6f, .69f, .5f, .055f, Theme.SoftText);
                    painter.DrawBox(.5f, .32f, .3f, .22f, .07f, Theme.SoftText);
                    painter.DrawDetail(Shape.MakeCapsule(.5f, .36f, .5f, .26f, .045f), Theme.Line);
                    break;
                case Icon.Star:
                    painter.DrawShape(Star(.5f, .48f, .44f, .45f), Gold);
                    painter.DrawDetail(Star(.5f, .48f, .2f, .45f), Theme.Hex("#ffe7b0"));
                    break;
                case Icon.Sparkle:
                    painter.DrawShape(Star4(.5f, .5f, .42f, .16f), Gold);
                    painter.DrawShape(Star4(.8f, .8f, .14f, .05f), Cream);
                    break;
                case Icon.Flask:
                    painter.DrawBox(.5f, .8f, .1f, .12f, .03f, Theme.SoftText);
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.40f, .72f, .60f, .72f, .86f, .14f, .14f, .14f), .05f), Theme.Hex("#e8f1f1"));
                    painter.DrawDetail(Shape.MakeRounded(Shape.MakePolygon(.27f, .42f, .73f, .42f, .84f, .17f, .16f, .17f), .03f), Theme.Violet);
                    painter.DrawDetail(Shape.MakeCircle(.42f, .3f, .05f), Cream);
                    break;
                case Icon.Gift:
                    painter.DrawBox(.5f, .36f, .36f, .26f, .05f, Theme.Coral);
                    painter.DrawBox(.5f, .62f, .42f, .09f, .04f, CoralDark);
                    painter.DrawDetail(Shape.MakeBox(.5f, .45f, .07f, .35f, 0), Gold);
                    painter.DrawShape(Shape.MakeRing(.38f, .8f, .1f, .04f), Gold);
                    painter.DrawShape(Shape.MakeRing(.62f, .8f, .1f, .04f), Gold);
                    break;
                case Icon.Gear:
                {
                    Sdf teeth = Shape.MakeCircle(.5f, .5f, .3f);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        teeth = Shape.MakeUnion(teeth, Shape.MakeCapsule(.5f + Mathf.Cos(angle) * .3f, .5f + Mathf.Sin(angle) * .3f, .5f + Mathf.Cos(angle) * .4f, .5f + Mathf.Sin(angle) * .4f, .07f));
                    }

                    painter.DrawShape(Shape.MakeDifference(teeth, Shape.MakeCircle(.5f, .5f, .13f)), Theme.SoftText);
                    break;
                }

                case Icon.Home:
                case Icon.House:
                    painter.DrawBox(.5f, .33f, .3f, .23f, .04f, Cream);
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .88f, .9f, .52f, .1f, .52f), .04f), Theme.Coral);
                    painter.DrawDetail(Shape.MakeBox(.5f, .22f, .08f, .12f, .03f), Wood);
                    break;
                case Icon.Planet:
                    // A round planet with a thin tilted ring; the ring's back half hides behind it.
                    painter.DrawCircle(.5f, .5f, .31f, Theme.Mint);
                    painter.DrawDetail(Shape.MakeCircle(.40f, .60f, .075f), Theme.Hex("#c4f3df"));
                    painter.DrawDetail(Shape.MakeCircle(.60f, .40f, .05f), MintDark);
                    painter.DrawShape(Shape.MakeDifference(Shape.MakeEllipseOutline(.5f, .5f, .47f, .12f, .028f, 18f),
                        Shape.MakeIntersection(Shape.MakeCircle(.5f, .5f, .335f), Shape.MakeHalfPlaneAbove(.5f, .5f, 18f))), Theme.Sun);
                    break;
                case Icon.Clock:
                case Icon.Hourglass:
                    painter.DrawCircle(.5f, .5f, .42f, Theme.Violet);
                    painter.DrawCircle(.5f, .5f, .33f, Cream);
                    painter.DrawDetail(Shape.MakeUnion(Shape.MakeCapsule(.5f, .5f, .5f, .74f, .04f), Shape.MakeCapsule(.5f, .5f, .67f, .42f, .04f)), Theme.NightDeep);
                    break;
                case Icon.Play:
                    painter.DrawBox(.5f, .5f, .42f, .32f, .1f, Theme.Sky);
                    painter.DrawDetail(Shape.MakeRounded(Shape.MakePolygon(.42f, .66f, .66f, .5f, .42f, .34f), .03f), Cream);
                    break;
                case Icon.Crown:
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.14f, .72f, .32f, .46f, .5f, .8f, .68f, .46f, .86f, .72f, .80f, .22f, .20f, .22f), .03f), Gold);
                    painter.DrawDetail(Shape.MakeBox(.5f, .29f, .3f, .04f, .02f), GoldDark);
                    break;
                case Icon.Close:
                    painter.DrawShape(Shape.MakeUnion(Shape.MakeCapsule(.28f, .28f, .72f, .72f, .07f), Shape.MakeCapsule(.28f, .72f, .72f, .28f, .07f)), Cream);
                    break;
                case Icon.Plus:
                    painter.DrawShape(Shape.MakeUnion(Shape.MakeCapsule(.24f, .5f, .76f, .5f, .07f), Shape.MakeCapsule(.5f, .24f, .5f, .76f, .07f)), Cream);
                    break;
                case Icon.Minus:
                    painter.DrawCapsule(.24f, .5f, .76f, .5f, .07f, Cream);
                    break;
                case Icon.Flower:
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
                        painter.DrawCircle(.5f + Mathf.Cos(angle) * .22f, .55f + Mathf.Sin(angle) * .22f, .16f, Theme.Hex("#ffb3c7"));
                    }

                    painter.DrawCircle(.5f, .55f, .13f, Gold);
                    break;
                case Icon.Meteor:
                    // A rock with a fiery tail streaming up and to the right.
                    painter.DrawCapsule(.86f, .86f, .44f, .44f, .15f, Theme.WithAlpha(Gold, .55f));
                    painter.DrawCapsule(.78f, .78f, .42f, .42f, .09f, Theme.Coral);
                    painter.DrawCircle(.38f, .38f, .25f, Theme.Hex("#b98a6e"));
                    painter.DrawDetail(Shape.MakeCircle(.31f, .44f, .07f), Theme.Hex("#8d6550"));
                    painter.DrawDetail(Shape.MakeCircle(.45f, .29f, .05f), Theme.Hex("#8d6550"));
                    break;
                case Icon.Ice:
                    painter.DrawPolygon(Theme.Hex("#d7f1ff"), .5f, .94f, .78f, .62f, .66f, .08f, .34f, .08f, .22f, .62f);
                    painter.DrawDetail(Shape.MakePolygon(.5f, .94f, .66f, .08f, .5f, .5f), Theme.Sky);
                    break;
                case Icon.Pod:
                    painter.DrawBox(.5f, .45f, .3f, .3f, .28f, Cream);
                    painter.DrawCircle(.5f, .5f, .13f, Theme.Sky);
                    painter.DrawBox(.5f, .14f, .38f, .05f, .05f, Stone);
                    painter.DrawCapsule(.5f, .76f, .5f, .9f, .03f, Stone);
                    break;
                case Icon.Dome:
                    painter.DrawShape(Shape.MakeIntersection(Shape.MakeCircle(.5f, .3f, .38f), Shape.MakeHalfPlaneAbove(.5f, .3f, 0f)), Theme.WithAlpha(Theme.Sky, .9f));
                    painter.DrawDetail(Shape.MakeLeaf(.4f, .42f, .12f), Theme.Mint);
                    painter.DrawDetail(Shape.MakeLeaf(.6f, .38f, .1f), MintDark);
                    painter.DrawBox(.5f, .24f, .42f, .06f, .05f, Stone);
                    break;
                case Icon.Flame:
                    painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .36f, .26f), Shape.MakePolygon(.5f, .94f, .27f, .42f, .73f, .42f), .05f), Theme.Coral);
                    painter.DrawShape(Shape.MakeSmoothUnion(Shape.MakeCircle(.5f, .32f, .14f), Shape.MakePolygon(.5f, .64f, .38f, .34f, .62f, .34f), .03f), Gold);
                    painter.DrawCapsule(.24f, .1f, .76f, .1f, .04f, Wood);
                    break;
                case Icon.Crate:
                    painter.DrawBox(.5f, .42f, .34f, .3f, .05f, Wood);
                    painter.DrawDetail(Shape.MakeUnion(Shape.MakeBox(.5f, .42f, .34f, .04f, 0), Shape.MakeBox(.5f, .42f, .04f, .3f, 0)), Theme.Hex("#8a5a3c"));
                    painter.DrawCircle(.76f, .76f, .13f, Gold);
                    break;
                case Icon.Tower:
                case Icon.Mist:
                    painter.DrawBox(.5f, .4f, .13f, .32f, .05f, Stone);
                    painter.DrawBox(.5f, .74f, .2f, .06f, .04f, Theme.SoftText);
                    painter.DrawCircle(.28f, .82f, .11f, Cream);
                    painter.DrawCircle(.42f, .88f, .1f, Cream);
                    painter.DrawCircle(.72f, .8f, .12f, Cream);
                    painter.DrawBox(.5f, .1f, .32f, .04f, .03f, Stone);
                    break;
                case Icon.Tree:
                    painter.DrawBox(.5f, .2f, .06f, .16f, .03f, Wood);
                    painter.DrawCircle(.5f, .58f, .3f, Theme.Mint);
                    painter.DrawDetail(Shape.MakeCircle(.4f, .66f, .08f), Theme.Hex("#c4f3df"));
                    painter.DrawCircle(.64f, .5f, .07f, Theme.Coral);
                    painter.DrawCircle(.38f, .48f, .06f, Theme.Coral);
                    break;
                case Icon.Lodge:
                    painter.DrawCircle(.5f, .62f, .32f, MintDark);
                    painter.DrawBox(.5f, .16f, .05f, .14f, .02f, Wood);
                    painter.DrawBox(.5f, .55f, .18f, .12f, .03f, Wood);
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .8f, .74f, .64f, .26f, .64f), .02f), Theme.Coral);
                    break;
                case Icon.Cup:
                    painter.DrawShape(Shape.MakeRing(.74f, .46f, .11f, .04f), Cream);
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.2f, .64f, .74f, .64f, .66f, .22f, .28f, .22f), .05f), Cream);
                    painter.DrawDetail(Shape.MakeBox(.47f, .6f, .25f, .04f, .02f), MintDark);
                    painter.DrawCapsule(.4f, .78f, .43f, .9f, .025f, Theme.WithAlpha(Cream, .7f));
                    painter.DrawCapsule(.54f, .76f, .57f, .88f, .025f, Theme.WithAlpha(Cream, .7f));
                    break;
                case Icon.Spire:
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.5f, .72f, .66f, .1f, .34f, .1f), .02f), Stone);
                    painter.DrawShape(Star4(.5f, .8f, .18f, .06f), Gold);
                    break;
                case Icon.Balloon:
                    painter.DrawCircle(.5f, .62f, .3f, Theme.Coral);
                    painter.DrawDetail(Shape.MakeBox(.5f, .62f, .07f, .3f, 0), Gold);
                    painter.DrawCapsule(.38f, .34f, .45f, .2f, .015f, Wood);
                    painter.DrawCapsule(.62f, .34f, .55f, .2f, .015f, Wood);
                    painter.DrawBox(.5f, .14f, .09f, .07f, .02f, Wood);
                    break;
                case Icon.Flag:
                    painter.DrawCapsule(.3f, .1f, .3f, .9f, .035f, Wood);
                    painter.DrawShape(Shape.MakeRounded(Shape.MakePolygon(.33f, .88f, .82f, .72f, .33f, .54f), .02f), Theme.Violet);
                    painter.DrawDetail(Shape.MakeCircle(.48f, .71f, .05f), Gold);
                    break;
            }
        }

        private static Sdf Star(float cx, float cy, float radius, float inner) => Shape.MakeStar(cx, cy, radius, inner, 5);

        private static Sdf Star4(float cx, float cy, float radius, float inner) => Shape.MakeStar(cx, cy, radius, inner / radius, 4);

        // ─── painter ─────────────────────────────────────────────────────

        /*
        ┏━ Painter ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  paints shapes into a texture; mono cuts details out
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      size     int   128
        ┃      isMono   bool
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      DrawShape(Sdf, Color)   →  void
        ┃      DrawDetail(Sdf, Color)  →  void
        ┃      BuildSprite(string)     →  Sprite
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Icons.Get   one per icon drawn
        */
        private sealed class Painter
        {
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

            public void DrawShape(Sdf shape, Color color) => DrawLayer(shape, color, false);

            /*
            ┌─ Painter ───────────────────────────────────────
            │  paints an inner mark; mono icons cut it out instead
            */
            public void DrawDetail(Sdf shape, Color color) => DrawLayer(shape, color, true);

            private void DrawLayer(Sdf shape, Color color, bool detail)
            {
                float aa = 1f / size;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float distance = shape((x + 0.5f) / size, (y + 0.5f) / size);
                        float cover = Mathf.Clamp01(0.5f - distance / aa);
                        if (cover <= 0)
                        {
                            continue;
                        }

                        int i = y * size + x;
                        Color destination = px[i];
                        if (isMono)
                        {
                            if (detail)
                            {
                                destination.a *= 1f - 0.62f * cover;
                                px[i] = destination;
                            }
                            else
                            {
                                float alpha = cover * color.a;
                                px[i] = new Color(1, 1, 1, alpha + destination.a * (1 - alpha));
                            }

                            continue;
                        }

                        float sa = cover * color.a;
                        float outA = sa + destination.a * (1 - sa);
                        Color rgb = outA > 0 ? (color * sa + destination * destination.a * (1 - sa)) / outA : color;
                        px[i] = new Color(rgb.r, rgb.g, rgb.b, outA);
                    }
                }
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
    ┃      MakeCircle(float, float, float)             →  Sdf
    ┃      MakeBox(float, float, float, float, float)  →  Sdf
    ┃      MakePolygon(params float[])                 →  Sdf, convex, any winding
    ┃      MakeStar(float, float, float, float, int)   →  Sdf
    ┃      MakeUnion(Sdf, Sdf)                         →  Sdf
    ┃      MakeDifference(Sdf, Sdf)                    →  Sdf
    */
    public static class Shape
    {
        private static float GetLength(float x, float y) => Mathf.Sqrt(x * x + y * y);

        public static Sdf MakeCircle(float cx, float cy, float radius) => (x, y) => GetLength(x - cx, y - cy) - radius;

        public static Sdf MakeBox(float cx, float cy, float hw, float hh, float cornerRadius) =>
            (x, y) => UiSprites.GetRoundedBoxDistance(x - cx, y - cy, hw, hh, Mathf.Min(cornerRadius, Mathf.Min(hw, hh)));

        public static Sdf MakeCapsule(float ax, float ay, float bx, float by, float radius) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float along = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
            return GetLength(pax - bax * along, pay - bay * along) - radius;
        };

        public static Sdf MakeRing(float cx, float cy, float radius, float halfWidth) => (x, y) => Mathf.Abs(GetLength(x - cx, y - cy) - radius) - halfWidth;

        /*
        ┌─ Shape ─────────────────────────────────────────
        │  outlines a tilted ellipse; the distance is approximate
        */
        public static Sdf MakeEllipseOutline(float cx, float cy, float rx, float ry, float halfWidth, float degrees)
        {
            float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad), sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float localX = dx * cosine + dy * sine, localY = -dx * sine + dy * cosine;
                float k = GetLength(localX / rx, localY / ry);
                // First-order distance: (k - 1) over the gradient's length.
                float gradient = GetLength(localX / (rx * rx), localY / (ry * ry)) / Mathf.Max(k, 1e-4f);
                return Mathf.Abs((k - 1f) / Mathf.Max(gradient, 1e-4f)) - halfWidth;
            };
        }

        public static Sdf MakeHalfPlaneAbove(float cx, float cy, float degrees)
        {
            float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad), sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return (x, y) => -(-(x - cx) * sine + (y - cy) * cosine);
        }

        public static Sdf MakePolygon(params float[] xy)
        {
            int vertexCount = xy.Length / 2;
            float area = 0;
            for (int i = 0; i < vertexCount; i++)
            {
                int j = (i + 1) % vertexCount;
                area += xy[i * 2] * xy[j * 2 + 1] - xy[j * 2] * xy[i * 2 + 1];
            }

            float sign = area >= 0 ? 1f : -1f;
            return (x, y) =>
            {
                float inside = float.MinValue;
                float nearest = float.MaxValue;
                for (int i = 0; i < vertexCount; i++)
                {
                    int j = (i + 1) % vertexCount;
                    float ax = xy[i * 2], ay = xy[i * 2 + 1], bx = xy[j * 2], by = xy[j * 2 + 1];
                    float ex = bx - ax, ey = by - ay;
                    float len = Mathf.Max(1e-6f, GetLength(ex, ey));
                    // Outward distance from this edge's line.
                    inside = Mathf.Max(inside, sign * ((x - ax) * ey - (y - ay) * ex) / len);
                    float along = Mathf.Clamp01(((x - ax) * ex + (y - ay) * ey) / (len * len));
                    nearest = Mathf.Min(nearest, GetLength(x - ax - ex * along, y - ay - ey * along));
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
        public static Sdf MakeStar(float cx, float cy, float radius, float inner, int pointCount) => (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float angle = Mathf.Atan2(dx, dy); // 0 = straight up
            float seg = Mathf.PI * 2 / pointCount;
            float offsetFromPoint = Mathf.Repeat(angle + seg / 2, seg) - seg / 2; // -seg/2..seg/2, 0 at a point
            float k = Mathf.Abs(offsetFromPoint) / (seg / 2); // 0 at a point, 1 between points
            float edge = Mathf.Lerp(radius, radius * inner, k);
            return (GetLength(dx, dy) - edge) * Mathf.Lerp(0.55f, 0.9f, k);
        };

        public static Sdf MakeLeaf(float cx, float cy, float radius) => MakeIntersection(MakeCircle(cx + radius * 0.5f, cy - radius * 0.2f, radius), MakeCircle(cx - radius * 0.5f, cy + radius * 0.2f, radius));

        public static Sdf MakeUnion(Sdf first, Sdf second) => (x, y) => Mathf.Min(first(x, y), second(x, y));

        public static Sdf MakeIntersection(Sdf first, Sdf second) => (x, y) => Mathf.Max(first(x, y), second(x, y));

        public static Sdf MakeDifference(Sdf shape, Sdf cutout) => (x, y) => Mathf.Max(shape(x, y), -cutout(x, y));

        public static Sdf MakeSmoothUnion(Sdf first, Sdf second, float k) => (x, y) =>
        {
            float da = first(x, y), db = second(x, y);
            float blend = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
            return Mathf.Lerp(db, da, blend) - k * blend * (1 - blend);
        };

        public static Sdf MakeRounded(Sdf shape, float radius) => (x, y) => shape(x, y) - radius;
    }
}
