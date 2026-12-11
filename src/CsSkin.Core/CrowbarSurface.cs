using System;

namespace CsSkin.Core
{
    /// <summary>Authored crowbar material reconstruction, independent of its old red finish.</summary>
    public static class CrowbarSurface
    {
        public const int Width=96,Height=16;
        // Original palette swatches identify structure/shading, never supply output color.
        // Old paint and bare-steel swatches map to the same structural shade classes.
        private static readonly int[,] Swatches={
            {41,34,52,0},{55,53,65,1},{74,47,56,1},
            {68,70,76,2},{116,49,59,2},{90,61,76,2},
            {95,104,104,3},{156,55,56,3},{107,82,105,3},
            {136,148,138,4},{121,116,110,4},{168,174,165,5}
        };
        private static readonly CosmeticPixel[] Steel={
            Rgb(40,43,50),Rgb(58,65,73),Rgb(81,91,99),
            Rgb(112,126,134),Rgb(151,169,175),Rgb(188,201,201)
        };
        public sealed class Surface
        {
            public readonly CosmeticPixel[] Substrate;
            // 0 = padding, 1 = structural ink, 2 = forged tips, 3 = coat-able shaft.
            public readonly byte[] Regions,Shades;
            internal readonly byte[] ShaftTop=new byte[Width],ShaftBottom=new byte[Width];
            internal Surface(CosmeticPixel[] substrate,byte[] regions,byte[] shades)
            {
                Substrate=substrate; Regions=regions; Shades=shades;
                for(int x=0;x<Width;x++) ShaftTop[x]=Height;
                for(int i=0;i<regions.Length;i++) if(regions[i]==3)
                {
                    int x=i%Width; byte y=(byte)(Height-1-i/Width);
                    ShaftTop[x]=Math.Min(ShaftTop[x],y);
                    ShaftBottom[x]=Math.Max(ShaftBottom[x],y);
                }
            }
        }
        private static CosmeticPixel Rgb(int r,int g,int b) => new CosmeticPixel(r/255f,g/255f,b/255f);
        private static CosmeticPixel WithAlpha(CosmeticPixel p,float alpha) => new CosmeticPixel(p.R,p.G,p.B,alpha);
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t)
        { t=Math.Max(0,Math.Min(1,t)); return new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t); }
        public static Surface Prepare(CosmeticPixel[] source)
        {
            if(source.Length!=Width*Height) throw new ArgumentException("Crowbar source must be 96 x 16.");
            var substrate=(CosmeticPixel[])source.Clone(); var regions=new byte[source.Length]; var shades=new byte[source.Length];
            for(int i=0;i<source.Length;i++)
            {
                var p=source[i]; if(p.A<.5f) continue;
                float best=float.MaxValue; byte shade=0;
                for(int j=0;j<Swatches.GetLength(0);j++)
                {
                    float dr=p.R*255-Swatches[j,0],dg=p.G*255-Swatches[j,1],db=p.B*255-Swatches[j,2];
                    float distance=dr*dr+dg*dg+db*db;
                    if(distance<best) {best=distance; shade=(byte)Swatches[j,3];}
                }
                int x=i%Width,y=Height-1-i/Width;
                shades[i]=shade;
                // Extend the lower hook/shaft and right tip without painting an
                // isolated patch on the upper hook's working face.
                regions[i]=(byte)(shade==0?1:x<12 || x>=88 || (x<22 && y<8)?2:3);
                substrate[i]=WithAlpha(Steel[shade],p.A);
            }
            return new Surface(substrate,regions,shades);
        }
        private static float Hash(uint seed,int x,int y)
        { unchecked { uint n=seed^(uint)x*73856093u^(uint)y*19349663u; n^=n>>16; n*=0x7feb352du; n^=n>>15; return (n&65535)/65535f; } }
        private static float Field(uint seed,float x,float y)
        {
            int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y); float fx=x-ix,fy=y-iy;
            fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy);
            float a=Hash(seed,ix,iy),b=Hash(seed,ix+1,iy),c=Hash(seed,ix,iy+1),d=Hash(seed,ix+1,iy+1);
            return (a+(b-a)*fx)*(1-fy)+(c+(d-c)*fx)*fy;
        }
        private static CosmeticPixel Lit(CosmeticPixel pigment,float shade,float alpha)
        { return new CosmeticPixel(Math.Min(1,pigment.R*shade),Math.Min(1,pigment.G*shade),Math.Min(1,pigment.B*shade),alpha); }
        public static CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state,CosmeticPixel? solid=null)
        { return Render(Prepare(source),state,solid); }
        internal static CosmeticPixel[] HarborTeal(CosmeticPixel[] source, ItemSkinState state)
        {
            var surface = Prepare(source);
            var paint = Render(surface,state,Rgb(46,150,144));
            if (state.OldPatch != null)
            {
                CrowbarRestoration.Apply(surface, paint, state.OldPatch);
                return paint;
            }
            for (int i=0;i<paint.Length;i++)
            {
                int x=i%Width;
                // A collar across the shaft follows the native cross-section and its red enamel shading.
                if (surface.Regions[i]!=3 || state.KeepStripe && x>=30 && x<44)
                    paint[i]=source[i];
            }
            return paint;
        }
        public static CosmeticPixel[] Render(Surface surface,ItemSkinState state,CosmeticPixel? solid=null)
        {
            var output=(CosmeticPixel[])surface.Substrate.Clone();
            for(int i=0;i<output.Length;i++)
            {
                if(surface.Regions[i]!=3) continue;
                int x=i%Width,y=Height-1-i/Width;
                bool edge=x==0 || x==Width-1 || y==0 || y==Height-1 || surface.Regions[i-1]!=3 || surface.Regions[i+1]!=3 || surface.Regions[i-Width]!=3 || surface.Regions[i+Width]!=3;
                float field=Field(state.Seed,x/5f,y/3f);
                float damage=.08f+.82f*field+.10f*Hash(state.Seed^0xA511E9B3u,x,y);
                if(edge) damage*=.48f;
                if(damage<state.WearUnits/10000f*.90f) continue;
                if(!solid.HasValue && (state.SkinId=="rust" || state.SkinId=="sapphire"))
                {
                    // Across-shaft coordinates follow its curved silhouette without
                    // altering source alpha; wear uses the current coating boundaries.
                    float across=(y-surface.ShaftTop[x])/(float)Math.Max(1,surface.ShaftBottom[x]-surface.ShaftTop[x]);
                    var pigmentColor=state.SkinId=="rust"?FinishPigments.Rust(state.Seed,x,y,7.5f):FinishPigments.Sapphire(state.Seed,(x-12)/75f,across,.25f);
                    byte level=surface.Shades[i];
                    float lighting=state.SkinId=="rust"?(level==1?.64f:level==2?.86f:level==3?1:1.06f):(level==1?.58f:level==2?.82f:level==3?1:1.12f);
                    var material=Lit(pigmentColor,lighting,1);
                    output[i]=WithAlpha(material,surface.Substrate[i].A);
                    continue;
                }
                CosmeticPixel pigment;
                float u=(x-12)/75f;
                if(solid.HasValue) pigment=solid.Value;
                else if(state.SkinId=="fade")
                    pigment=u<.48f?Mix(Rgb(223,172,66),Rgb(205,85,109),u/.48f):Mix(Rgb(205,85,109),Rgb(112,84,178),(u-.48f)/.52f);
                else pigment=Mix(Rgb(99,65,43),Rgb(164,111,64),Field(state.Seed^723u,x/6f,y/3f));
                // Apply authored lighting to new pigment, without blending original RGB.
                float shade=surface.Shades[i]==1?.48f:surface.Shades[i]==2?.72f:surface.Shades[i]==3?1f:surface.Shades[i]==4?1.16f:1.30f;
                output[i]=new CosmeticPixel(Math.Min(1,pigment.R*shade),Math.Min(1,pigment.G*shade),Math.Min(1,pigment.B*shade),surface.Substrate[i].A);
            }
            return output;
        }
    }
}
