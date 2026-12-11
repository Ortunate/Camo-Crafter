using System;

namespace CsSkin.Core
{
    // Per-source material reconstruction. Coordinates are native, top-left.
    // Only palette/geometry rules are shipped; source sprites stay in the game.
    public sealed class OtherSurface
    {
        public readonly string Name,Atlas;
        public readonly int Width,Height;
        private OtherSurface(string name,string atlas,int width,int height)
        {Name=name;Atlas="Items/"+atlas;Width=width;Height=height;}
        public static readonly OtherSurface[] All={
            new OtherSurface("small_smoke","itematlas",16,32),
            new OtherSurface("small_flash","itematlas",16,32),
            new OtherSurface("stun_gun","items_weapons_ranged_energy",64,48),
            new OtherSurface("c4","itematlas",48,48)
        };
        public static OtherSurface? Find(string? name,string? atlas,int width,int height)
        {foreach(var p in All)if(p.Name==name && p.Atlas==atlas && p.Width==width && p.Height==height)return p;return null;}
        private static CosmeticPixel RGB(int r,int g,int b,float a=1)=>new CosmeticPixel(r/255f,g/255f,b/255f,a);
        private static readonly CosmeticPixel[] Steel={RGB(34,36,44),RGB(44,49,58),RGB(59,67,76),RGB(86,99,110),RGB(119,134,145),RGB(155,171,181),RGB(185,197,202)};
        private static readonly CosmeticPixel[] Matte={RGB(34,36,42),RGB(42,45,51),RGB(54,59,65),RGB(74,82,91),RGB(99,109,119),RGB(130,140,150),RGB(163,172,180)};
        // Remove source hues while keeping graphic contrast: smoke's band is
        // darker than its casing, and stun-gun stripes are brighter than theirs.
        private static readonly int[,] Smoke={
            {41,34,52,0},{47,43,58,1},{55,53,65,2},{68,70,76,2},
            {95,104,104,2},{136,148,138,3},{168,174,165,4},{213,210,184,5},
            {94,43,69,1},{116,49,59,2},{156,55,56,3}
        };
        private static readonly int[,] Flash={
            {41,34,52,0},{58,55,45,2},{77,84,56,3},{92,111,70,4},
            {132,133,82,5},{170,169,130,6},{121,116,110,4},
            {100,83,85,3},{136,148,138,5},{168,174,165,6}
        };
        private static readonly int[,] Stun={
            {41,34,52,0},{47,43,58,1},{55,53,65,2},{68,70,76,3},
            {83,88,91,4},{95,104,104,4},{121,116,110,5},{168,174,165,6},
            {146,140,74,5},{186,188,65,6},{213,210,184,6}
        };
        private static readonly int[,] Charge={
            {41,34,52,0},{55,53,65,1},{69,57,67,1},{79,70,75,2},
            {100,83,85,3},{121,116,110,4},{136,148,138,5},{168,174,165,6},
            {68,70,76,2},{83,88,91,3},{95,104,104,4},
            {128,146,155,4},{138,191,187,5},{119,112,129,3},{107,82,105,2},
            {77,84,56,2},{65,63,45,1},
            {178,107,78,3},{187,145,101,4},{224,208,155,6},{155,74,61,2},
            {133,55,55,2},{100,52,59,1}
        };
        private static bool ColorIs(CosmeticPixel p,int r,int g,int b)=>
            Math.Abs(p.R*255-r)<.5f && Math.Abs(p.G*255-g)<.5f && Math.Abs(p.B*255-b)<.5f;
        private bool StunMark(CosmeticPixel p,int x,int y)=>
            x>=20 && x<=48 && y>=4 && y<=15 &&
            (ColorIs(p,146,140,74)||ColorIs(p,186,188,65)||ColorIs(p,213,210,184));
        private static bool SmokeBand(CosmeticPixel p)=>
            ColorIs(p,94,43,69)||ColorIs(p,116,49,59)||ColorIs(p,156,55,56);
        private static bool FlashMark(CosmeticPixel p,int y)=>
            y>=17 && y<=22 && (ColorIs(p,121,116,110)||ColorIs(p,132,133,82)||ColorIs(p,170,169,130));
        private byte Region(CosmeticPixel p,int x,int y,byte shade)
        {
            if(shade==0)return 1;
            switch(Name)
            {
                case "small_smoke":
                    // Lever, pin and neck are separate from the canister coating.
                    if(y<8 || x>=12 || (x>=4 && x<=8 && y<=10))return 4;
                    // Recover the source band's curved silhouette, including its
                    // side returns and lower center; do not paint a rectangular box.
                    return (byte)(y==11 || y==12?3:SmokeBand(p)?5:2);
                case "small_flash":
                    if(y<7 || x>=12 || (x>=5 && x<=8 && y<=9))return 4;
                    // Follow the central light strokes including their left rim.
                    // The isolated lower highlight is casing, not an accent.
                    // Dark gaps inside the central graphic stay casing-colored.
                    return (byte)(FlashMark(p,y)?5:y>=14 && y<=16?3:2);
                case "stun_gun":
                    if(x>=24 && x<=30 && y>=22 && y<=25)return 4;
                    if((x<=22 && y>=21) || (x>=37 && y>=19 && y<=25))return 3;
                    return (byte)(StunMark(p,x,y)?5:2);
                default:
                    // Keep actual wires, the keypad/display, connector and label.
                    // Straps get their own matte material; cyan is not bare metal.
                    if(y<=10 || (x>=19 && x<=33 && y>=14 && y<=25) ||
                       (x>=10 && x<=11 && y>=15 && y<=22) ||
                       (x>=8 && x<=13 && y>=33 && y<=38) ||
                       (x>=30 && x<=37 && y>=34 && y<=39) ||
                       ColorIs(p,178,107,78)||ColorIs(p,187,145,101)||
                       ColorIs(p,224,208,155)||ColorIs(p,155,74,61) ||
                       (x<=17 && y>=26 && y<=33 && (ColorIs(p,68,70,76)||ColorIs(p,55,53,65))))return 4;
                    if((x>=14 && x<=17)||(x>=38 && x<=41))return 3;
                    return 2;
            }
        }
        public sealed class Surface
        {
            public readonly CosmeticPixel[] Substrate;
            // 0 low-alpha padding, 1 ink, 2 casing, 3 secondary, 4 functional,
            // 5 authored accent. Region 5 shares wear boundaries with the casing.
            public readonly byte[] Regions,Shades;
            internal Surface(CosmeticPixel[] p,byte[] r,byte[] s){Substrate=p;Regions=r;Shades=s;}
        }
        public Surface Prepare(CosmeticPixel[] source)
        {
            if(source.Length!=Width*Height)throw new ArgumentException("Unexpected Other source dimensions.");
            var pixels=(CosmeticPixel[])source.Clone();var regions=new byte[source.Length];var shades=new byte[source.Length];
            var swatches=Name=="small_smoke"?Smoke:Name=="small_flash"?Flash:Name=="stun_gun"?Stun:Charge;
            for(int i=0;i<source.Length;i++)
            {
                var c=source[i];if(c.A<.5f)continue;
                int x=i%Width,y=Height-1-i/Width;float best=float.MaxValue;byte shade=0;
                for(int s=0;s<swatches.GetLength(0);s++)
                {float r=c.R*255-swatches[s,0],g=c.G*255-swatches[s,1],b=c.B*255-swatches[s,2],d=r*r+g*g+b*b;if(d<best){best=d;shade=(byte)swatches[s,3];}}
                byte region=Region(c,x,y,shade);regions[i]=region;shades[i]=shade;
                // C4 functional details are deliberately unpainted original art.
                if(Name=="c4" && region==4)continue;
                var neutral=(region==3 || Name=="c4" || Name=="stun_gun"?Matte:Steel)[shade];
                pixels[i]=new CosmeticPixel(neutral.R,neutral.G,neutral.B,c.A);
            }
            return new Surface(pixels,regions,shades);
        }
        private static float Hash(uint seed,int x,int y)
        {unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        private static float Field(uint seed,float x,float y)
        {int a=(int)Math.Floor(x),b=(int)Math.Floor(y);float u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);return (Hash(seed,a,b)*(1-u)+Hash(seed,a+1,b)*u)*(1-v)+(Hash(seed,a,b+1)*(1-u)+Hash(seed,a+1,b+1)*u)*v;}
        private static byte Group(byte r)=>r==5?(byte)2:r;
        public CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state)=>Render(Prepare(source),state);
        public CosmeticPixel[] Render(Surface surface,ItemSkinState state,CosmeticPixel? solid=null)
        {
            var pixels=(CosmeticPixel[])surface.Substrate.Clone();
            for(int i=0;i<pixels.Length;i++)
            {
                byte r=surface.Regions[i];if(r!=2 && r!=3 && r!=5)continue;
                int x=i%Width,y=Height-1-i/Width;byte group=Group(r);
                bool edge=x==0 || y==0 || x==Width-1 || y==Height-1 || Group(surface.Regions[i-1])!=group || Group(surface.Regions[i+1])!=group || Group(surface.Regions[i-Width])!=group || Group(surface.Regions[i+Width])!=group;
                // Smaller coherent chips fit the narrow canisters; no static/noise
                // layer is added to intact solid or anodized pigments.
                float scale=Width==16?2.5f:4f;
                float threshold=.10f+.80f*Field(state.Seed,x/scale,y/3f)+.10f*Hash(state.Seed^0xA511E9B3u,x,y);
                if(edge)threshold*=.52f;
                if(threshold<state.WearUnits/10000f*.90f)continue;
                CosmeticPixel pigment;
                bool secondary=r==3,accent=r==5;
                if(solid.HasValue)pigment=solid.Value;
                else switch(state.SkinId)
                {
                    case "sand": pigment=secondary?RGB(140,128,96):Name=="small_smoke" && accent?RGB(145,126,88):RGB(181,165,122);break;
                    case "navy": pigment=secondary?RGB(54,73,96):accent?(Name=="small_smoke"?RGB(28,53,86):RGB(48,88,133)):RGB(45,75,115);break;
                    default: pigment=accent || (Name=="c4" && secondary)?RGB(187,94,42):secondary?RGB(61,69,77):RGB(66,76,85);break;
                }
                byte shade=surface.Shades[i];float light=shade==0?.50f:shade==1?.60f:shade==2?.72f:shade==3?.92f:shade==4?1.08f:shade==5?1.24f:1.40f;
                // Navy responds with cool, stepped plane highlights. Other paints
                // stay matte; no source hue or smooth high-resolution gloss is added.
                float sheen=!solid.HasValue && state.SkinId=="navy" && !secondary?Math.Max(0,shade-3)*.022f:0;
                pixels[i]=new CosmeticPixel(Math.Min(1,pigment.R*light+sheen*.55f),Math.Min(1,pigment.G*light+sheen*.85f),Math.Min(1,pigment.B*light+sheen),pixels[i].A);
            }
            return pixels;
        }
    }
}
