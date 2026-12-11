using System;
using System.Linq;

namespace CsSkin.Core
{
    public sealed class AttachmentSurface
    {
        public const string Atlas="Items/items_mod";
        public readonly string AtlasPath;
        public readonly string Name;
        public readonly int Width,Height;
        private AttachmentSurface(string name,int w,int h,string atlas=Atlas){Name=name;Width=w;Height=h;AtlasPath=atlas;}
        public static readonly AttachmentSurface[] All={
            new AttachmentSurface("10mm_mag_ext_view",16,26),new AttachmentSurface("10mm_mag_smg_box_item",32,32),
            new AttachmentSurface("10mm_mag_smg_high_view",32,32),new AttachmentSurface("10mm_mag_smg_view",17,32),
            new AttachmentSurface("10mm_mag_view",16,16),new AttachmentSurface("22_mag_ext_view",16,16),new AttachmentSurface("22_mag_view",16,16),
            new AttachmentSurface("barrel_view",32,16),new AttachmentSurface("bipod_view",48,48),new AttachmentSurface("bottle_view",48,16),
            new AttachmentSurface("compensator_view",16,16),new AttachmentSurface("gl_view",64,28),new AttachmentSurface("grip_view",48,32),
            new AttachmentSurface("laser2_view",32,15),new AttachmentSurface("laser_toy_view",47,16),new AttachmentSurface("laser_view",32,16),
            new AttachmentSurface("rds_makeshift_view",16,31),new AttachmentSurface("rds_view2",16,16),
            new AttachmentSurface("short_stock_view",32,32),new AttachmentSurface("silencer2_view",48,16),
            new AttachmentSurface("silencer_view",32,16),new AttachmentSurface("stock_view",48,32)
        };
        // Native 1.0.1 placements select these views for existing magazines
        // and sights. Retain the original views for code-defined placements.
        public static readonly AttachmentSurface[] RuntimeProfiles=All.Concat(new[]{
            new AttachmentSurface("10mm_mag_smg_box_view",16,32),
            new AttachmentSurface("22_mag_item",16,32),new AttachmentSurface("22_mag_high_item",16,32),
            new AttachmentSurface("22_mag_ext_item",16,48),
            new AttachmentSurface("rds_view",16,16,"Items/items_mod2"),
            new AttachmentSurface("makeshift_rds_view",16,16,"Items/items_mod2")
        }).ToArray();
        public static AttachmentSurface? Find(string? atlas,string? name,int w,int h)
        {foreach(var p in RuntimeProfiles)if(p.AtlasPath==atlas && p.Name==name && p.Width==w && p.Height==h)return p;return null;}
        private static CosmeticPixel RGB(int r,int g,int b)=>new CosmeticPixel(r/255f,g/255f,b/255f);
        private static readonly CosmeticPixel[] Steel={RGB(36,38,46),RGB(45,50,59),RGB(61,70,81),RGB(87,101,112),RGB(123,141,151),RGB(164,180,185)};
        private static readonly CosmeticPixel[] Polymer={RGB(35,36,42),RGB(43,44,51),RGB(53,55,63),RGB(72,76,84),RGB(94,101,108),RGB(123,132,138)};
        private static readonly int[,] Swatches={
            {41,34,52,0},{47,43,58,1},{55,53,65,2},{57,46,60,1},
            {68,70,76,3},{80,80,83,3},{95,104,104,4},{136,148,138,5},{168,174,165,5},
            {128,146,155,3},{196,196,176,4},{213,210,184,5},
            {74,47,56,2},{116,49,59,2},{133,55,55,4},{155,74,61,5}
        };
        private bool Secondary(int x,int y,CosmeticPixel c)
        {
            switch(Name)
            {
                case "stock_view":return x<31 || y>13;
                case "short_stock_view":return y>=12;
                case "grip_view":return x>=14 && y>=10;
                case "gl_view":return x>=17 && x<=36 && y>=17;
                case "bipod_view":return y>=39;
                case "bottle_view":return c.R>.65f && c.B<c.R;
                default:return Name.StartsWith("10mm_",StringComparison.Ordinal)||Name.StartsWith("22_",StringComparison.Ordinal);
            }
        }
        private bool Functional(int x,int y,CosmeticPixel c)
        {
            bool warm=c.R>c.G*1.2f && c.R>c.B*1.2f;
            bool blue=c.B>c.R*1.25f && c.G>c.R*1.1f;
            switch(Name)
            {
                case "laser_view":case "laser_toy_view":return warm;
                case "laser2_view":return blue;
                case "rds_view2":case "rds_makeshift_view":case "rds_view":case "makeshift_rds_view":return warm;
                case "gl_view":return x>=7 && x<=15 && y>=15 && y<=21;
                case "grip_view":return x>=4 && x<=13 && y>=3 && y<=10;
                case "bipod_view":return x>=13 && x<=25 && y>=8 && y<=12;
                default:return false;
            }
        }
        public sealed class Surface
        {
            public readonly CosmeticPixel[] Substrate;
            // 0 padding, 1 ink/void, 2 metal housing, 3 polymer/secondary,
            // 4 protected functional detail. Original graphics have separate shades.
            public readonly byte[] Regions,Shades,Details;
            internal Surface(CosmeticPixel[] p,byte[] r,byte[] s,byte[] d){Substrate=p;Regions=r;Shades=s;Details=d;}
        }
        public Surface Prepare(CosmeticPixel[] source)
        {
            if(source.Length!=Width*Height)throw new ArgumentException("Unexpected attachment dimensions.");
            var output=(CosmeticPixel[])source.Clone();var regions=new byte[source.Length];var shades=new byte[source.Length];var details=new byte[source.Length];
            for(int i=0;i<source.Length;i++)
            {
                var c=source[i];if(c.A<.5f)continue;
                int x=i%Width,y=Height-1-i/Width;
                if(Functional(x,y,c)){regions[i]=4;continue;}
                float best=float.MaxValue;byte shade=0;
                for(int s=0;s<Swatches.GetLength(0);s++)
                {float r=c.R*255-Swatches[s,0],g=c.G*255-Swatches[s,1],b=c.B*255-Swatches[s,2],d=r*r+g*g+b*b;if(d<best){best=d;shade=(byte)Swatches[s,3];}}
                bool secondary=Secondary(x,y,c);
                regions[i]=(byte)(shade<=1?1:secondary?3:2);shades[i]=shade;
                if(c.R>c.G*1.2f && c.R>c.B*1.2f && shade>=2)details[i]=shade;
                var neutral=(secondary?Polymer:Steel)[shade];output[i]=new CosmeticPixel(neutral.R,neutral.G,neutral.B,c.A);
            }
            return new Surface(output,regions,shades,details);
        }
        private static float Hash(uint seed,int x,int y){unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        public CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state,CoatingSurfaceContext context,CosmeticPixel? solid=null)
        {
            if(context.Role!=CoatingSurfaceRole.MountedComponent || context.Category!=CoatingCategory.Firearm || context.Atlas!=AtlasPath || context.Name!=Name || SkinCatalog.Find(state.SkinId)?.Pool!=Pool.Firearm)return (CosmeticPixel[])source.Clone();
            return Render(Prepare(source),state,context,solid);
        }
        public CosmeticPixel[] Render(Surface surface,ItemSkinState state,CoatingSurfaceContext context,CosmeticPixel? solid=null)
        {
            var output=(CosmeticPixel[])surface.Substrate.Clone();
            for(int i=0;i<output.Length;i++)
            {
                byte r=surface.Regions[i];if(r!=2 && r!=3)continue;
                int x=i%Width,y=Height-1-i/Width;
                bool edge=x==0 || y==0 || x==Width-1 || y==Height-1 || surface.Regions[i-1]!=r || surface.Regions[i+1]!=r || surface.Regions[i-Width]!=r || surface.Regions[i+Width]!=r;
                float threshold=.10f+.72f*Hash(state.Seed,x/3,y/3)+.18f*Hash(state.Seed^0xA511E9B3u,x,y);
                if(edge)threshold*=.48f;
                if(threshold<state.WearUnits/10000f*.90f)continue;
                context.Map(x+.5f,y+.5f,Width,Height,out float hx,out float hy);
                bool detail=surface.Details[i]!=0;
                var paint=solid??FirearmPigments.Sample(state.SkinId,state.Seed,(int)Math.Floor(hx),(int)Math.Floor(hy),r==3,false,detail);
                if(!solid.HasValue && detail && state.SkinId=="mesh")paint=RGB(173,163,117);
                byte shade=surface.Shades[i];float light=shade==2?.72f:shade==3?1:shade==4?1.15f:1.3f;
                output[i]=new CosmeticPixel(Math.Min(1,paint.R*light),Math.Min(1,paint.G*light),Math.Min(1,paint.B*light),output[i].A);
            }
            return output;
        }
    }
}
