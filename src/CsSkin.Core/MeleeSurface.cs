using System;

namespace CsSkin.Core
{
    // Per-source material layouts. Source RGB identifies authored shade classes only;
    // coated regions and worn substrate never blend back to the old finish.
    public sealed class MeleeSurface
    {
        public readonly string Name,Atlas;
        public readonly int Width,Height;
        private readonly int start,end;
        private readonly float patchSize,bandSlope;
        private readonly bool vertical;
        private MeleeSurface(string name,int w,int h,int a,int b,float patches,float slope,bool upright=false,string atlas="items_weapons_melee")
        {Name=name;Width=w;Height=h;start=a;end=b;patchSize=patches;bandSlope=slope;vertical=upright;Atlas="Items/"+atlas;}
        public static readonly MeleeSurface[] All={
            new MeleeSurface("kitchen_cleaver",80,32,34,77,9,.70f),
            new MeleeSurface("combat_knife_2",80,16,26,79,7,.32f),
            new MeleeSurface("combat_machete",144,16,35,143,13,.25f),
            new MeleeSurface("kitchen_knife",80,16,31,77,7,.45f),
            new MeleeSurface("skinning_knife",64,16,29,62,5,.42f),
            new MeleeSurface("hatchet",64,32,33,60,7,.55f,true),
            new MeleeSurface("glass_shard_shiv",48,16,1,46,5,.60f),
            new MeleeSurface("box_cutter",64,16,3,40,6,.35f),
            new MeleeSurface("pipe",80,32,2,77,10,.20f),
            new MeleeSurface("stun_baton",96,16,21,73,9,.18f),
            new MeleeSurface("tazer",32,48,7,25,5,.60f,true,"items_sec")
        };
        public static MeleeSurface? Find(string? name,string? atlas,int w,int h)
        {foreach(var p in All) if(p.Name==name && p.Atlas==atlas && p.Width==w && p.Height==h) return p; return null;}
        private static CosmeticPixel RGB(int r,int g,int b,float a=1)=>new CosmeticPixel(r/255f,g/255f,b/255f,a);
        private static readonly int[,] Palette={
            {41,34,52,0},{47,43,58,0},{55,53,65,1},{57,46,60,1},
            {68,70,76,2},{95,104,104,3},{128,146,155,3},{138,191,187,4},{213,210,184,5},
            {136,148,138,4},{168,174,165,5},
            // Orange housing and green hatchet: remove old pigmentation explicitly.
            {204,119,85,3},{204,185,135,4},{155,74,61,2},{133,55,55,1},
            {119,112,129,3},{107,82,105,2},{187,145,101,3},{178,107,78,3},{186,137,83,3},
            {122,176,83,3},{61,130,63,2},{168,187,127,4},{65,96,63,1}
        };
        private static readonly CosmeticPixel[] Steel={RGB(40,43,50),RGB(58,65,73),RGB(81,91,99),RGB(112,126,134),RGB(151,169,175),RGB(188,201,201)};
        private static bool IsColor(CosmeticPixel c,int r,int g,int b)=>Math.Abs(c.R*255-r)<.6f && Math.Abs(c.G*255-g)<.6f && Math.Abs(c.B*255-b)<.6f;
        private bool InMaterial(int x,int y,CosmeticPixel c)
        {
            if(Name=="skinning_knife" && x<29 && (IsColor(c,186,137,83) || IsColor(c,204,185,135)))return true;
            if(Name=="box_cutter" && x>=40 && x<=59 && y>=3 && y<=9)return true;
            if(x<start || x>=end) return false;
            switch(Name)
            {
                case "tazer": return y>=14 && y<=27;
                case "glass_shard_shiv": return x<12 || x>=29 || IsColor(c,128,146,155) || IsColor(c,138,191,187) || IsColor(c,213,210,184);
                case "hatchet": return y>=3 && (x>=42 || y<=10);
                default:return true;
            }
        }
        public sealed class Surface
        {
            public readonly CosmeticPixel[] Substrate;
            public readonly byte[] Regions,Shades;
            internal Surface(CosmeticPixel[] p,byte[] r,byte[] s){Substrate=p;Regions=r;Shades=s;}
        }
        public Surface Prepare(CosmeticPixel[] source)
        {
            if(source.Length!=Width*Height) throw new ArgumentException("Unexpected melee sprite dimensions.");
            var pixels=(CosmeticPixel[])source.Clone(); var regions=new byte[source.Length];var shades=new byte[source.Length];
            for(int i=0;i<source.Length;i++)
            {
                var c=source[i];int x=i%Width,y=Height-1-i/Width;
                if(c.A<.5f || !InMaterial(x,y,c)) continue;
                float best=float.MaxValue;byte shade=0;
                for(int j=0;j<Palette.GetLength(0);j++)
                {
                    float r=c.R*255-Palette[j,0],g=c.G*255-Palette[j,1],b=c.B*255-Palette[j,2],distance=r*r+g*g+b*b;
                    if(distance<best){best=distance;shade=(byte)Palette[j,3];}
                }
                // Keep the blade bevel and structural ink bare. Housing highlight rims
                // remain paintable; box cutter slider and tazer recesses remain dark.
                // The tazer's hazard stripes are old paint, not engraved geometry.
                if(Name=="tazer" && y>=17 && y<=24 && x>=8 && x<=23)
                    shade=(byte)(x==8 || x==23?2:x<=10?4:3);
                regions[i]=(byte)(shade==0?1:2);shades[i]=shade;
                if(Name=="box_cutter" && (x>=40 || (x>=26 && x<=35 && y>=5 && y<=7 && (IsColor(c,107,82,105) || IsColor(c,119,112,129) || IsColor(c,128,146,155)))))
                {
                    // Retracted blade visible inside the handle slot is bare steel too.
                    // Keep the black thumb slider separate from both blade and housing.
                    if(shade!=0)shade=(byte)(y>=8?5:IsColor(c,95,104,104)?3:IsColor(c,107,82,105)?3:4);
                    regions[i]=1;shades[i]=shade;
                }
                var metal=Steel[shade];
                pixels[i]=new CosmeticPixel(metal.R,metal.G,metal.B,c.A);
            }
            bool blade=Name.Contains("knife") || Name=="kitchen_cleaver" || Name=="combat_machete" || Name=="hatchet";
            if(blade) for(int x=start;x<end;x++)
            {
                int bottom=-1,top=Height;
                for(int y=0;y<Height;y++){int i=(Height-1-y)*Width+x;if(regions[i]!=0){top=Math.Min(top,y);bottom=Math.Max(bottom,y);}}
                for(int y=top;y<=bottom;y++)
                {
                    int i=(Height-1-y)*Width+x;if(regions[i]!=2)continue;
                    // Reconstruct a clean face: original cream/teal scratches are not
                    // baked wear. The cutting bevel is located from the silhouette.
                    byte shade=shades[i]>=3?(byte)3:shades[i];
                    if(y>=bottom-1 && (Name!="hatchet" || y>=23)){shade=5;regions[i]=1;}
                    else if(y==top+1)shade=4;
                    shades[i]=shade;var metal=Steel[shade];pixels[i]=new CosmeticPixel(metal.R,metal.G,metal.B,source[i].A);
                }
            }
            return new Surface(pixels,regions,shades);
        }
        private static float Hash(uint seed,int x,int y){unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        private static float Field(uint seed,float x,float y)
        {int a=(int)Math.Floor(x),b=(int)Math.Floor(y);float u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);return (Hash(seed,a,b)*(1-u)+Hash(seed,a+1,b)*u)*(1-v)+(Hash(seed,a,b+1)*(1-u)+Hash(seed,a+1,b+1)*u)*v;}
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t){t=Math.Max(0,Math.Min(1,t));return new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t);}
        public CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state)=>Render(Prepare(source),state);
        public CosmeticPixel[] Render(Surface surface,ItemSkinState state,CosmeticPixel? solid=null)
        {
            var result=(CosmeticPixel[])surface.Substrate.Clone();
            var top=new int[Width];var bottom=new int[Width];for(int x=0;x<Width;x++)top[x]=Height;
            for(int i=0;i<result.Length;i++)if(surface.Regions[i]==2){int x=i%Width,y=Height-1-i/Width;top[x]=Math.Min(top[x],y);bottom[x]=Math.Max(bottom[x],y);}
            for(int i=0;i<result.Length;i++)
            {
                if(surface.Regions[i]!=2)continue;
                int x=i%Width,y=Height-1-i/Width;
                bool edge=x==0 || x==Width-1 || y==0 || y==Height-1 || surface.Regions[i-1]!=2 || surface.Regions[i+1]!=2 || surface.Regions[i-Width]!=2 || surface.Regions[i+Width]!=2;
                float damage=.08f+.82f*Field(state.Seed,x/5f,y/3f)+.10f*Hash(state.Seed^0xA511E9B3u,x,y);
                if(edge)damage*=.48f;
                if(damage<state.WearUnits/10000f*.90f)continue;
                float u=(x-start)/(float)Math.Max(1,end-start-1),v=(y-top[x])/(float)Math.Max(1,bottom[x]-top[x]);
                if(vertical){u=Name=="hatchet"?(y-3)/25f:(y-14)/13f;v=(x-start)/(float)(end-start-1);}
                if(Name=="pipe" && x>58){u=(56+y-4)/77f;v=(x-59)/17f;}
                if(Name=="skinning_knife" && x<29){u=(x-6)/19f;v=y-10;}
                byte level=surface.Shades[i];float light=level==1?.48f:level==2?.72f:level==3?1:level==4?1.16f:1.30f;
                CosmeticPixel pigment;
                if(solid.HasValue)pigment=solid.Value;
                else if(state.SkinId=="rust")
                {
                    pigment=FinishPigments.Rust(state.Seed,x,y,patchSize);
                    light=level==1?.64f:level==2?.86f:level==3?1:1.06f;
                }
                else if(state.SkinId=="sapphire")
                {
                    pigment=FinishPigments.Sapphire(state.Seed,u,v,bandSlope);
                    light=level==1?.58f:level==2?.82f:1;
                }
                else pigment=u<.48f?Mix(RGB(223,172,66),RGB(205,85,109),u/.48f):Mix(RGB(205,85,109),RGB(112,84,178),(u-.48f)/.52f);
                result[i]=new CosmeticPixel(Math.Min(1,pigment.R*light),Math.Min(1,pigment.G*light),Math.Min(1,pigment.B*light),surface.Substrate[i].A);
            }
            return result;
        }
    }
}
