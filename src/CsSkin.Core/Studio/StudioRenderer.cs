using System;

namespace CsSkin.Core
{
    // Shared protected surface maps and compact motif sampler.
    public static class StudioRenderer
    {
        public const int AlgorithmVersion=2;
        public const int AllFamilies=(1<<12)-1;
        internal static int Index(string id)
        {
            for(int i=0;i<StudioCatalog.Entries.Length;i++)if(StudioCatalog.Entries[i].Id==id)return i;
            return -1;
        }

        public sealed class Surface
        {
            public readonly byte[] Mask;
            public readonly CosmeticPixel[] Bare;
            internal readonly byte[] Shade;
            internal readonly int W,H;
            internal readonly bool Arc,Vertical;
            internal Surface(int w,int h,CosmeticPixel[] pixels,byte[] shade,bool vertical,bool arc)
            { W=w;H=h;Mask=new byte[w*h];Shade=shade;Bare=(CosmeticPixel[])pixels.Clone();Vertical=vertical;Arc=arc; }
        }
        // In shipping sprite data y increases upwards in the pixel array. Region checks use native top-left.
        // The prototype does not infer an eligible category from a sprite's name. It only lends a known mask.
        public static Surface? Prepare(CosmeticPixel[] source,int w,int h,CoatingSurfaceContext context)
        {
            if(w<=0||h<=0||(long)w*h!=source.Length||source.Length>8_000_000)throw new ArgumentException("Invalid sprite size.");
            if(context.Category==CoatingCategory.Armor||context.Category==CoatingCategory.Unsupported)return null;
            byte[] regions,shades;CosmeticPixel[] bare;
            int kind;
            bool vertical=false,arc=false;
            if(context.Role==CoatingSurfaceRole.MountedComponent)
            {
                var m=AttachmentSurface.Find(context.Atlas,context.Name,w,h);
                if(m==null)return null;
                var s=m.Prepare(source);regions=s.Regions;shades=s.Shades;bare=s.Substrate;
                // Attached parts use their local silhouette.
                kind=4;vertical=h>w*1.2f;
            }
            else if(context.Atlas==BoxCutterTreatment.Atlas && context.Name=="crowbar" && w==CrowbarSurface.Width && h==CrowbarSurface.Height)
            {
                var s=CrowbarSurface.Prepare(source);regions=s.Regions;shades=s.Shades;bare=s.Substrate; kind=3;arc=true;
            }
            else if(MeleeSurface.Find(context.Name,context.Atlas,w,h) is MeleeSurface m)
            {
                var s=m.Prepare(source);regions=s.Regions;shades=s.Shades;bare=s.Substrate;kind=0;
                vertical=context.Name=="tazer"||context.Name=="hatchet";arc=context.Name=="pipe";
            }
            else if(FirearmSurface.Find(context.Name,context.Atlas,w,h) is FirearmSurface f)
            {
                var s=f.Prepare(source);regions=s.Regions;shades=s.Shades;bare=s.Substrate;kind=1;
            }
            else if(OtherSurface.Find(context.Name,context.Atlas,w,h) is OtherSurface o)
            {
                var s=o.Prepare(source);regions=s.Regions;shades=s.Shades;bare=s.Substrate;kind=2;vertical=w==16;
            }
            else
            {
                // For unregistered weapon sprites protect border ink, bright details and cut-outs.
                int size=source.Length;
                regions=new byte[size];shades=new byte[size];bare=new CosmeticPixel[size];
                for(int i=0;i<size;i++)
                {
                    var pixel=source[i];
                    float y=.299f*pixel.R+.587f*pixel.G+.114f*pixel.B;
                    if(y<.135f||y>.87f)continue;
                    shades[i]=(byte)Math.Min(6,(int)(y*8));
                    bare[i]=new CosmeticPixel(y*.95f,y,y*1.04f,pixel.A);
                    regions[i]=2;
                }
                kind=1;vertical=h>w;
            }

            var p=new Surface(w,h,source,shades,vertical,arc);
            for(int i=0;i<source.Length;i++)
            {
                if(source[i].A<.5f)continue;
                int x=i%w,y=h-1-i/w;
                byte r=regions[i],mask=0;
                if(kind==3){if(r==3)mask=1;}
                else if(kind==0)
                {
                    // Keep kitchen knife blade, bevel and rivets. Use the original grip shades only.
                    if(context.Name==StationPair.Mate)
                    {
                        var c=source[i];
                        if(x<30 && (Near(c,68,70,76)||Near(c,95,104,104))){mask=1;bare[i]=new CosmeticPixel(.31f,.33f,.36f,c.A);shades[i]=(byte)(Near(c,95,104,104)?4:3);}
                    }
                    else if(r==2)
                    {
                        if(context.Name=="pipe")
                        { if(x>=6&&x<=56&&y>=4&&y<=11)mask=1; }
                        else mask=1;
                    }
                }
                else if(kind==2)
                {
                    if(r==2)mask=1;
                    // Subdue old stun markings. Smoke's curved band and C4's straps stay original.
                    if(r==5 && context.Name=="stun_gun")mask=2;
                    if(r==5 && context.Name=="small_flash")mask=2;
                }
                else if(kind==1 || kind==4)
                {
                    if(r==2 || (kind==4 && r==3))mask=1;
                    // Retain the housing recesses, seams, original accents and grip.
                }
                // Pixel-accurate silhouette, holes and border ink remain exactly the source.
                if(x==0||x==w-1||y==0||y==h-1||source[i-1].A<.5f||source[i+1].A<.5f||
                    source[i-w].A<.5f||source[i+w].A<.5f)mask=0;
                if(mask==0)continue;
                p.Mask[i]=mask;p.Bare[i]=bare[i];
            }
            return p;
        }
        private static bool Near(CosmeticPixel c,int r,int g,int b)=>
            Math.Abs(c.R*255-r)<.51f&&Math.Abs(c.G*255-g)<.51f&&Math.Abs(c.B*255-b)<.51f;

        // Distinct seed domain from motifs. Threshold independent of wear, so wear is monotone.
        private static float Hash(uint seed,int x,int y)
        {
            unchecked {uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}
        }
        private static float Sat(float x)=>Math.Max(0,Math.Min(1,x));
        private static float Dist(float u,float v)=>Math.Abs(u-v);
        private static CosmeticPixel Lit(CosmeticPixel p,float k,float edge,float a)=>new CosmeticPixel(
            Sat(p.R*k+edge),Sat(p.G*k+edge),Sat(p.B*k+edge),a);

        // Returns an independent copy even when disabled or unsupported. No texture or file I/O.
        public static CosmeticPixel[] Render(CosmeticPixel[] source,int w,int h,ItemSkinState state,
            CoatingSurfaceContext context,int enabledFamilies, out int painted, out int signature)
        {
            painted=signature=0;
            var output=(CosmeticPixel[])source.Clone();
            int id=Index(state.SkinId);
            if(id<0||(enabledFamilies&(1<<(id/8)))==0)return output;
            var s=Prepare(source,w,h,context);
            if(s==null)return output;
            bool vertical=s.Vertical;
            int length=vertical?h:w, breadth=vertical?w:h;
            var lo=new int[length]; var hi=new int[length];
            var arc=new float[length];int min=length,max=-1,wide=0,area=0;
            for(int a=0;a<length;a++){lo[a]=breadth;hi[a]=-1;}
            for(int i=0;i<s.Mask.Length;i++)if(s.Mask[i]==1)
            {
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                lo[a]=Math.Min(lo[a],b);hi[a]=Math.Max(hi[a],b);min=Math.Min(min,a);max=Math.Max(max,a);area++;
            }
            if(area<12||max-min<5)return output;
            for(int a=min;a<=max;a++)
            {
                wide=Math.Max(wide,hi[a]-lo[a]+1);
                if(a==min)continue;
                float d=s.Arc&&hi[a]>=0&&hi[a-1]>=0?.5f*(lo[a]+hi[a]-lo[a-1]-hi[a-1]):0;
                arc[a]=arc[a-1]+(float)Math.Sqrt(1+d*d);
            }
            bool tiny=wide<8||max-min<16||area<72;
            if(id>=88 && tiny && area<32)return output; // pictorial miniatures without space fail closed.
            var item=StudioCatalog.Entries[id];
            var bank=StudioNarrow.UsesBank(id+1,context.Name)?StudioNarrow.Select(s.Mask,w,h,vertical):null;
            for(int i=0;i<output.Length;i++)
            {
                byte mask=s.Mask[i];
                if(mask==0)continue;
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                if(a<min||a>max||hi[a]<0)continue;
                float u=arc[max]>0?arc[a]/arc[max]:0;
                float v=Sat((b-lo[a])/(float)Math.Max(1,hi[a]-lo[a]));
                int channel=mask==2?0:StudioCatalog.Motif(id,u,v,state.Seed,tiny);
                if(bank!=null&&mask==1)
                {
                    // Keep the panel hierarchy of each specialization even when
                    // the full painted patch straddles a boundary or inset widget.
                    if(!bank.Pixels[i])channel=0;
                    else channel=StudioNarrow.Sample(id+1,
                        (a-bank.U0)/(float)Math.Max(1,bank.U1-bank.U0),
                        bank.V1==bank.V0?.5f:(b-bank.V0)/(float)(bank.V1-bank.V0));
                }
                if(channel==3){output[i]=s.Bare[i];if(mask==1)signature++;continue;}
                bool edge=b==lo[a]||b==hi[a]||a==min||a==max;
                var seed=state.Seed^0xC13FA9A9u;
                float wear=.1f+.72f*Hash(seed,x/3,y/3)+.18f*Hash(seed^42043u,x,y);
                if(edge)wear*=.58f;
                if(wear<state.WearUnits*.000075f){output[i]=s.Bare[i];continue;}
                var p=channel==2?item.Accent:channel==1?item.Ink:item.Body;
                float k=.64f+s.Shade[i]*.107f;
                float sheen=id<8&&s.Shade[i]>=5?.035f:0;
                if(id>=8&&id<16)k=Math.Min(k,1.16f);
                output[i]=Lit(p,k,sheen,source[i].A);painted++;
                if(channel==2)signature++;
            }
            return output;
        }
    }
}
