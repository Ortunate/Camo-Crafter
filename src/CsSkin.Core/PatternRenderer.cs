using System;

namespace CsSkin.Core
{
    public readonly struct CosmeticPixel
    {
        public readonly float R,G,B,A;
        public CosmeticPixel(float r,float g,float b,float a=1) { R=r; G=g; B=b; A=a; }
    }
    public static class PatternRenderer
    {
        public const int Version=26;
        // Explicit contexts are used for new surface categories. Unknown future
        // categories (including armor) fail closed instead of using generic paint.
        public static CosmeticPixel[] Render(CosmeticPixel[] source,int width,int height,ItemSkinState state,CoatingSurfaceContext context)
        {
            if(width<=0 || height<=0 || (long)width*height!=source.Length)throw new ArgumentException("Invalid image dimensions.");
            if(context.Category==CoatingCategory.Unsupported || context.Category==CoatingCategory.Armor)return (CosmeticPixel[])source.Clone();
            if(StudioRenderer.Index(state.SkinId)>=0)return StudioPortrait.Paint(source,width,height,state,context);
            if(context.Role==CoatingSurfaceRole.MountedComponent)
                return AttachmentSurface.Find(context.Atlas,context.Name,width,height)?.Render(source,state,context) ?? (CosmeticPixel[])source.Clone();
            return Render(source,width,height,state,context.Name,context.Atlas);
        }
        // Legacy motif comparison for offline rendering checks.
        public static CosmeticPixel[] RenderStudio(CosmeticPixel[] source,int width,int height,
            ItemSkinState state,CoatingSurfaceContext context,int enabledFamilies,out int painted,out int signature)
            => StudioRenderer.Render(source,width,height,state,context,enabledFamilies,out painted,out signature);
        private static float Noise(uint seed,int x,int y)
        {
            unchecked { uint n=seed^(uint)x*73856093u^(uint)y*19349663u; n^=n>>16; n*=0x7feb352du; n^=n>>15; return (n&65535)/65535f; }
        }
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t,float shade,float alpha)
        { t=Math.Max(0,Math.Min(1,t)); return new CosmeticPixel((a.R+(b.R-a.R)*t)*shade,(a.G+(b.G-a.G)*t)*shade,(a.B+(b.B-a.B)*t)*shade,alpha); }
        private static float Smooth(float a,float b,float value)
        { float t=Math.Max(0,Math.Min(1,(value-a)/(b-a))); return t*t*(3-2*t); }
        private static float Field(uint seed,float x,float y)
        {
            int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
            float fx=Smooth(0,1,x-ix),fy=Smooth(0,1,y-iy);
            float a=Noise(seed,ix,iy),b=Noise(seed,ix+1,iy),c=Noise(seed,ix,iy+1),d=Noise(seed,ix+1,iy+1);
            return (a+(b-a)*fx)*(1-fy)+(c+(d-c)*fx)*fy;
        }
        private static float Line(float value,float center,float halfWidth,float feather)
        { return 1-Smooth(halfWidth,halfWidth+feather,Math.Abs(value-center)); }
        public static CosmeticPixel[] Render(CosmeticPixel[] source,int width,int height,ItemSkinState state,string? spriteName=null,string? atlas=null)
        {
            if(width<=0 || height<=0 || (long)width*height!=source.Length) throw new ArgumentException("Invalid image dimensions.");
            if(StudioRenderer.Index(state.SkinId)>=0)
                return StudioPortrait.Paint(source,width,height,state,new CoatingSurfaceContext(
                    CoatingCategory.OtherWeapon,CoatingSurfaceRole.Host,atlas??"",spriteName??""));
            if(state.SkinId==BoxCutterTreatment.Finish)
            {
                if (state.OldPatch==null && atlas==BoxCutterTreatment.Atlas && spriteName==StationPair.Mate && width==80 && height==16)
                    return BoxCutterTreatment.RenderMate(source,state);
                if (!state.RegisterBars && state.OldPatch==null && atlas==BoxCutterTreatment.Atlas && spriteName=="pipe" && width==80 && height==32)
                    return BoxCutterTreatment.RenderPipe(source,state);
                if (!state.RegisterBars && atlas==BoxCutterTreatment.Atlas && spriteName=="crowbar" &&
                    width==CrowbarSurface.Width && height==CrowbarSurface.Height)
                    return CrowbarSurface.HarborTeal(source,state);
                return state.OldPatch == null ? BoxCutterTreatment.Render(source,width,height,atlas,spriteName,state) :
                    (CosmeticPixel[])source.Clone();
            }
            var output=(CosmeticPixel[])source.Clone();
            if(SkinCatalog.Find(state.SkinId)==null) return output;
            if(spriteName=="crowbar" && atlas=="Items/items_weapons_melee" && width==CrowbarSurface.Width && height==CrowbarSurface.Height)
                return CrowbarSurface.Render(source,state);
            var layout=WeaponFinish.Find(spriteName,atlas,width,height);
            var melee=MeleeSurface.Find(spriteName,atlas,width,height);
            if(melee!=null) return melee.Render(source,state);
            var firearm=FirearmSurface.Find(spriteName,atlas,width,height);
            if(firearm!=null)return firearm.Render(source,state);
            var other=OtherSurface.Find(spriteName,atlas,width,height);
            if(other!=null)return other.Render(source,state);
            if(layout!=null) return layout.Render(source,state);
            // Use visible bounds, not atlas padding or absolute texel count, for motif scale.
            int left=width,right=-1,bottom=height,top=-1;
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) if(source[y*width+x].A>0)
            { left=Math.Min(left,x); right=Math.Max(right,x); bottom=Math.Min(bottom,y); top=Math.Max(top,y); }
            if(right<left) return output;
            float span=Math.Max(1,Math.Max(right-left,top-bottom));
            float feather=Math.Max(.003f,.55f/span);
            CosmeticPixel first,second;
            switch(state.SkinId)
            {
                case "rust": first=new CosmeticPixel(.22f,.12f,.06f); second=new CosmeticPixel(.65f,.29f,.10f); break;
                case "fade": first=new CosmeticPixel(.98f,.68f,.15f); second=new CosmeticPixel(.55f,.10f,.80f); break;
                case "sapphire": first=new CosmeticPixel(.03f,.10f,.39f); second=new CosmeticPixel(.18f,.55f,.98f); break;
                case "mesh": first=new CosmeticPixel(.24f,.32f,.15f); second=new CosmeticPixel(.66f,.60f,.36f); break;
                case "elite": first=new CosmeticPixel(.23f,.25f,.27f); second=new CosmeticPixel(.68f,.49f,.24f); break;
                case "redline": first=new CosmeticPixel(.22f,.23f,.25f); second=new CosmeticPixel(.76f,.08f,.09f); break;
                case "sand": first=new CosmeticPixel(.59f,.46f,.29f); second=new CosmeticPixel(.84f,.74f,.54f); break;
                case "navy": first=new CosmeticPixel(.03f,.10f,.25f); second=new CosmeticPixel(.20f,.40f,.66f); break;
                default: first=new CosmeticPixel(.22f,.24f,.25f); second=new CosmeticPixel(.85f,.34f,.08f); break;
            }
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                int at=y*width+x; var pixel=source[at]; if(pixel.A<=0) continue;
                bool edge=x==0 || y==0 || x==width-1 || y==height-1 || source[at-1].A<=0 || source[at+1].A<=0 || source[at-width].A<=0 || source[at+width].A<=0;
                float luminance=pixel.R*.299f+pixel.G*.587f+pixel.B*.114f;
                // Keep ink outlines, recesses and the existing outer silhouette intact.
                if(edge || luminance<=.18f) continue;
                float u=(x-left)/span,v=(y-bottom)/span;
                float broad=Field(state.Seed,u*9,v*9),fine=Field(state.Seed^0xA511E9B3u,u*37,v*37);
                bool nearEdge=source[at-1].A<1 || source[at+1].A<1 || source[at-width].A<1 || source[at+width].A<1;
                // Coherent chips replace per-pixel static. Thresholding remains monotonic.
                float damage=.10f+.72f*broad+.18f*fine;
                if(nearEdge) damage*=.55f;
                if(damage<state.WearUnits/10000f*.68f) continue;
                float pattern;
                switch(state.SkinId)
                {
                    case "rust": pattern=.75f*broad+.25f*fine; break;
                    case "fade": pattern=.85f*u+.15f*v; break;
                    case "sapphire": pattern=.25f+.5f*Field(state.Seed,u*4,v*5)+.15f*(float)Math.Sin(u*14+v*9); break;
                    case "mesh":
                        float mesh=(float)(Math.Cos((u+v)*90)*Math.Cos((u-v)*90));
                        pattern=.52f+.12f*broad-.18f*Smooth(.45f,.8f,mesh); break;
                    case "elite": pattern=Smooth(.68f,.70f,u)*(1-Smooth(.84f,.86f,u))*.85f; break;
                    case "redline": pattern=Math.Max(Line(v,.20f+.04f*u,.008f,feather),Line(v,.46f-.08f*u,.007f,feather)); break;
                    case "sand": pattern=.50f+.12f*broad; break;
                    case "navy": pattern=.35f+.25f*v+.06f*broad; break;
                    default: pattern=Smooth(.66f,.68f,u)*(1-Smooth(.88f,.90f,u)); break;
                }
                // Preserve source contrast instead of lifting every shadow to a flat color.
                float shade=Math.Min(1.25f,luminance/.55f);
                var painted=Mix(first,second,pattern,shade,pixel.A);
                output[at]=Mix(pixel,painted,.92f*Smooth(.18f,.40f,luminance),1,pixel.A);
            }
            return output;
        }
    }
}
