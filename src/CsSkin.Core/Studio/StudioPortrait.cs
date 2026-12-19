using System;
using System.Collections.Generic;

namespace CsSkin.Core
{
    // Normalized panels fitted within the model paint mask.
    public static class StudioPortrait
    {
        private static readonly string[] names = {"box_cutter","crowbar","pipe","kitchen_knife",
            "printed_gun","glock_receiver","heavy_smg","10mm_mag_view","small_smoke","small_flash","stun_gun","c4"};
        // Model-specific layout timing: window start/cutoff, rail depth, and end bands.
        private static readonly float[,] cuts = {
            {.17f,.70f,.26f,.23f}, {.16f,.81f,.29f,.17f}, {.12f,.86f,.30f,.22f},
            {.18f,.80f,.31f,.21f}, {.20f,.76f,.25f,.19f}, {.18f,.82f,.27f,.22f},
            {.14f,.86f,.23f,.16f}, {.10f,.87f,.29f,.24f}, {.12f,.84f,.27f,.19f},
            {.08f,.88f,.28f,.22f}, {.18f,.78f,.24f,.23f}, {.15f,.83f,.24f,.20f}
        };
        private static readonly string[] trade = {
            "industrial_thermal_tile","industrial_harness","industrial_radiator","industrial_weld_bead",
            "industrial_beacon_windows","industrial_folded_sail","industrial_orbit_rings","industrial_honeycomb_core",
            "daily_soda","daily_apron","daily_vine","daily_cloth","daily_vinyl","daily_stitch","daily_pinwheel","daily_ticket"
        };
        private static readonly string[] stencil = {"st_harbor_hook","st_broken_span","st_oxygen_valve","st_blind_port",
            "st_moon_stencil","st_missing_piece","st_rivet_rows","st_departure"};
        private static readonly string[] scenes = {"scene_dock","scene_eclipse","scene_night","scene_whale",
            "scene_lighthouse","scene_bottle","scene_drift","scene_train"};
        internal static readonly string[] Studies = {
            "iron_amber","iron_juniper","iron_nacre","iron_rose","iron_ochre","iron_lagoon","iron_plum","iron_ice",
            "cer_salt","cer_coral","cer_celadon","cer_cobalt","cer_honey","cer_lilac","cer_ink","cer_tea",
            "grid_cinder","grid_moss","grid_drift","grid_fog","grid_lichen","grid_tide","grid_brick","grid_ash",
            "sig_beacon","sig_metro","sig_sonar","sig_lime","sig_magenta","sig_clay","sig_ivory","sig_arctic"
        };
        internal static readonly string[] Extended = {
            "lam_onion","lam_tidewood","lam_chipboard","lam_vinyl","lam_fault","lam_spar","lam_candy","lam_rings",
            "topo_crater","topo_peaks","topo_gully","topo_shelf","topo_delta","topo_rift","topo_eye","topo_grid",
            "in_peacock_eye","in_sea_glass","in_brass_bough","in_old_board","in_corona","in_pearl_chain","in_charm","in_bright_window",
            "organic_permafrost","organic_reed","organic_tiger_tide","organic_salt_lake","organic_scree","organic_shed_scale","organic_canopy_shade","organic_spore"
        };
        public const int LayoutCount = 6;
        private static bool ExtendedFixed(int a) => (a/8) switch {
            0=>StudioLaminateR3.Fixed(a%8), 1=>StudioTopoR3.Fixed(a%8),
            2=>StudioInlayR3.Fixed(a%8), _=>StudioOrganicR3.Fixed(a%8) };
        private static bool StudyFixed(int a) => (a/8) switch {
            0=>StudioFacetedR3.Fixed(a%8), 1=>StudioCeramicR3.Fixed(a%8),
            2=>StudioPixelR3.Fixed(a%8), _=>StudioStationR3.Fixed(a%8) };
        public static bool IsFixed(string id)
        {
            int e=Array.IndexOf(Extended,id),a=Array.IndexOf(Studies,id),t=Array.IndexOf(stencil,id),scene=Array.IndexOf(scenes,id);
            return e>=0?ExtendedFixed(e):a>=0?StudyFixed(a):t>=0?StencilFixed(t):scene>=0?StudioSceneR3.Fixed(scene):id=="daily_pinwheel";
        }
        private static bool StencilFixed(int number) => number==3||number==5;


        private static float Sat(float x) => Math.Max(0,Math.Min(1,x));
        private static uint Mix(uint n)
        {
            unchecked {n^=n>>16;n*=0x7feb352du;n^=n>>15;n*=0x846ca68bu;return n^(n>>16);}
        }
        private static float Unit(uint n) => (Mix(n)&65535u)/65535f;

        // Mask labels: zero original/protected, one main pigment, two trim,
        // three spot accent. These provisional layouts only subtract from legal
        // R2 regions. Native artwork layouts must be separately calibrated.
        public static byte[] Layout(CosmeticPixel[] source,int w,int h,CoatingSurfaceContext c,int layout)
            => Layout(source,w,h,c,layout,StudioRenderer.Prepare(source,w,h,c));
        private static byte[] Layout(CosmeticPixel[] source,int w,int h,CoatingSurfaceContext c,int layout,StudioRenderer.Surface? use)
        {
            var output = new byte[source.Length];
            int m = Array.IndexOf(names,c.Name);
            if(m<0)m=c.Role==CoatingSurfaceRole.MountedComponent?7:w>2*h?1:h>w?8:4;
            if(use==null||layout<0||layout>=LayoutCount)return output;
            bool vertical = use.Vertical && c.Name!="10mm_mag_view";
            var lo=new int[vertical?h:w];var hi=new int[lo.Length];
            for(int i=0;i<lo.Length;i++){lo[i]=int.MaxValue;hi[i]=-1;}
            int min=lo.Length,max=-1;
            for(int i=0;i<output.Length;i++)if(use.Mask[i]==1)
            {
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                lo[a]=Math.Min(lo[a],b);hi[a]=Math.Max(hi[a],b);
                min=Math.Min(min,a);max=Math.Max(max,a);
            }
            if(max-min<4)return output;
            for(int i=0;i<output.Length;i++)if(use.Mask[i]==1)
            {
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                float u=(a-min)/(float)(max-min);
                float v=lo[a]==hi[a]?.5f:(b-lo[a])/(float)(hi[a]-lo[a]);
                float left=cuts[m,0],right=cuts[m,1],rail=cuts[m,2],end=cuts[m,3];
                if(layout==0) output[i]=(byte)(v<rail||v>1-rail?2:1); // framed panel
                if(layout==1 && u>=left&&u<=right) output[i]=(byte)(v<rail*.55f?2:1); // bounded insert
                if(layout==2 && (v<=rail||v>=1-rail||u<end)) output[i]=(byte)(u<end?3:2); // edge rails / cap
                if(layout==3)
                {
                    // Paired blocks following the profile: layer color spans the
                    // broader side; the narrower side reads as a contrast panel.
                    float seam=(left+right)*.5f, gap=(m==7||m==8||m==9)?.045f:.068f;
                    if(Math.Abs(u-seam)>=gap)
                        output[i]=(byte)(u<end?3:u>seam?2:1);
                }
                if(layout==4)
                {
                    // Offset diagonal reveal, narrow gap across clean material.
                    float edge=u-(.39f+left*.42f+(v-.5f)*(.21f+rail*.70f));
                    if(Math.Abs(edge)>(m==7?.045f:.062f))
                        output[i]=(byte)(edge<0?1:v>1-rail?3:2);
                }
                if(layout==5)
                {
                    // Surviving original material is the separator, not another dye.
                    float stop=(right+.92f)*.5f;
                    if(u<=end*.72f || u>=stop) output[i]=2;
                    else if(u>end*1.28f && u<stop-.078f)
                        output[i]=(byte)(u<.49f?1:u<.58f?3:1);
                }
            }
            return output;
        }
        public static bool Rare(string id,uint seed)
        {
            int k=Array.IndexOf(trade,id), study=Array.IndexOf(Studies,id), e=Array.IndexOf(Extended,id);
            if(e>=0)return !ExtendedFixed(e)&&(Mix(seed^((uint)(e+121)*0x45D9F3Bu))&31u)==0;
            if(study>=0)return study/8!=1&&!StudyFixed(study)&&(Mix(seed^((uint)(study+1)*0x45D9F3Bu))&31u)==0;
            int t=Array.IndexOf(stencil,id),scene=Array.IndexOf(scenes,id);
            if(t>=0)return !StencilFixed(t)&&(Mix(seed^((uint)(t+49)*0x45D9F3Bu))&31u)==0;
            if(scene>=0)return !StudioSceneR3.Fixed(scene)&&(Mix(seed^((uint)(scene+89)*0x45D9F3Bu))&31u)==0;
            return k>=0 && k!=14 && (Mix(seed ^ ((uint)(k+1)*0x9E3779B9u))&31u)==0;
        }
        public static bool IsAllowed(string finishId,string spriteName)
        {
            if(SceneReadabilityHold(finishId,spriteName))return false;
            bool tiny=spriteName=="small_smoke"||spriteName=="small_flash"||spriteName=="10mm_mag_view";
            return !(tiny&&(finishId=="scene_dock"||finishId=="scene_bottle")||
                spriteName=="pipe"&&finishId=="industrial_thermal_tile"||
                spriteName=="small_flash"&&finishId=="organic_spore"||
                spriteName=="c4"&&finishId=="scene_night");
        }
        internal static CosmeticPixel[] Paint(CosmeticPixel[] source,int w,int h,ItemSkinState state,CoatingSurfaceContext c)
        {
            if(!IsAllowed(state.SkinId,c.Name))return (CosmeticPixel[])source.Clone();
            var result=RenderProof(source,w,h,state,c,-1,out var regions,out _,out _);
            // Thin or disconnected parts may not have room for the selected panel.
            for(int i=0;i<regions.Length;i++)if(regions[i]!=0)return result;
            return StudioRenderer.Render(source,w,h,state,c,StudioRenderer.AllFamilies,out _,out _);
        }

        // State: 0 original/protected; 1 intact dye/glaze; 2 foil or clay;
        // 3 bare. Readability marks are sampled independently from wear states.
        public static CosmeticPixel[] RenderProof(CosmeticPixel[] source,int w,int h,ItemSkinState state,
            CoatingSurfaceContext c,int layout,out byte[] regions,out int mark,out byte[] materialState)
        {
            materialState=new byte[source.Length];
            var output=(CosmeticPixel[])source.Clone();regions=new byte[source.Length];mark=0;
            int k=Array.IndexOf(trade,state.SkinId),study=Array.IndexOf(Studies,state.SkinId);
            int e=Array.IndexOf(Extended,state.SkinId);
            int family=e>=0?4+e/8:study<0?-1:study/8, variant=e>=0?e%8:study%8;
            uint artSeed=IsFixed(state.SkinId)?0:state.Seed;
            int st=Array.IndexOf(stencil,state.SkinId), scene=Array.IndexOf(scenes,state.SkinId);
            if(family<0&&st<0&&scene<0&&k<0)return output;
            var use=StudioRenderer.Prepare(source,w,h,c);
            if(use==null)return output;
            bool autoLayout=layout==-1;
            if(autoLayout)layout=family switch {
                0=>StudioFacetedR3.Layouts[variant],1=>StudioCeramicR3.Layouts[variant],
                2=>StudioPixelR3.Layouts[variant],
                3=>StationLayout(variant,c.Name),4=>StudioLaminateR3.Layouts[variant],
                5=>StudioTopoR3.Layouts[variant],6=>StudioInlayR3.Layouts[variant],
                7=>StudioOrganicR3.Layouts[variant],
                _=>st>=0?StudioDarkStencil.Finishes[st].Layout:scene>=0?StudioSceneR3.Layouts[scene]:StudioTradeR3.Layouts[k] };
            // Zone 2 spans a nearly disconnected outline on these tiny plates;
            // prefer a dual band, which still preserves negative space.
            if(autoLayout&&layout==2 && (family==4||family==5||family==7) &&
                (c.Name=="10mm_mag_view"||c.Name=="small_flash"))layout=5;
            regions=Layout(source,w,h,c,layout,use);
            bool coverageArt=layout>=3;
            byte[] art=new byte[source.Length];
            var glaze=family==1?new float[source.Length]:Array.Empty<float>();
            var visited=new bool[source.Length];var queue=new int[source.Length];
            List<int> best=new List<int>();
            for(int i=0;i<regions.Length;i++)
            {
                // Edge-only study uses its painted rails as stage; other studies use the main island.
                if(visited[i]||!(layout==2?regions[i]!=0:regions[i]==1))continue;
                visited[i]=true;int top=1;queue[0]=i;
                for(int j=0;j<top;j++)
                {
                    int at=queue[j];
                    for(int direction=0;direction<4;direction++)
                    {
                        int q=direction switch {0=>at%w>0?at-1:-1,1=>at%w<w-1?at+1:-1,2=>at-w,_=>at+w};
                        if(q<0||q>=regions.Length||visited[q]||!(layout==2?regions[q]!=0:regions[q]==1))continue;
                        visited[q]=true;queue[top++]=q;
                    }
                }
                if(top>best.Count)best=new List<int>(new ArraySegment<int>(queue,0,top));
            }
            if(coverageArt)
            {
                // Intentional gaps do not break pattern flow across two zones.
                best.Clear();
                for(int i=0;i<regions.Length;i++)if(regions[i]!=0)best.Add(i);
            }
            if(best.Count<8){Array.Clear(regions,0,regions.Length);return output;}
            bool vertical=use.Vertical && c.Name!="10mm_mag_view";
            int a0=int.MaxValue,b0=int.MaxValue,a1=0,b1=0;
            foreach(int i in best)
            {
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                a0=Math.Min(a0,a);a1=Math.Max(a1,a);b0=Math.Min(b0,b);b1=Math.Max(b1,b);
            }
            if(a1-a0<3 || b1-b0<1){Array.Clear(regions,0,regions.Length);return output;}
            // Supervisor plates show a diagonal magazine wall. Fit its long axis to
            // the connected paint bank, not the 16x16 sprite box or fixed vertical UV.
            bool diagonal=c.Name=="10mm_mag_view";
            double mx=0,my=0,xx=0,yy=0,xy=0;
            float ux=1,uy=0,axisMin=0,axisMax=1,sideMin=0,sideMax=1;
            if(diagonal)
            {
                foreach(int i in best){mx+=i%w;my+=h-1-i/w;}
                mx/=best.Count;my/=best.Count;
                foreach(int i in best)
                {
                    double dx=i%w-mx,dy=h-1-i/w-my;xx+=dx*dx;yy+=dy*dy;xy+=dx*dy;
                }
                float theta=(float)(.5*Math.Atan2(2*xy,xx-yy));
                ux=(float)Math.Cos(theta);uy=(float)Math.Sin(theta);
                axisMin=sideMin=float.PositiveInfinity;axisMax=sideMax=float.NegativeInfinity;
                foreach(int i in best)
                {
                    float x=i%w,y=h-1-i/w,a=x*ux+y*uy,b=-x*uy+y*ux;
                    axisMin=Math.Min(axisMin,a);axisMax=Math.Max(axisMax,a);
                    sideMin=Math.Min(sideMin,b);sideMax=Math.Max(sideMax,b);
                }
            }
            
            bool rare=Rare(state.SkinId,state.Seed);
            float axisLength=diagonal?axisMax-axisMin+1:a1-a0+1;
            float sideLength=diagonal?sideMax-sideMin+1:b1-b0+1;
            bool narrow=sideLength<6;
            bool compactScene=narrow||axisLength<10||best.Count<33;
            // Recognizable subjects need a bounded stamp; a 70-by-5 paint
            // bank must not stretch a moon, whale or valve over its whole length.
            float desired=k==14?1.3f:k==12?2.1f:family==3?(layout==1?1.7f:2.15f)
                :family==6&&layout==1?2.35f:family==0?4.4f:scene>=0?(scene==7&&compactScene?3.65f:scene==5||scene==7?2.85f:scene==3?(compactScene?3.2f:2.65f):1.95f)
                :st>=0?(st==1?3.25f:st==6?8:st==7?2.6f:1.8f):100;
            float aspect=Math.Max(1,axisLength/(sideLength*desired));
            float phase=IsFixed(state.SkinId)?0:Unit(artSeed^0xCAC17u)-.5f;
            foreach(int i in best)
            {
                int x=i%w,y=h-1-i/w,a=vertical?y:x,b=vertical?x:y;
                float u=(a-a0+.5f)/(a1-a0+1),v=(b-b0+.5f)/(b1-b0+1);
                if(diagonal)
                {
                    u=(x*ux+y*uy-axisMin+.5f)/(axisMax-axisMin+1);
                    v=(-x*uy+y*ux-sideMin+.5f)/(sideMax-sideMin+1);
                }
                if(family==3&&layout==3)
                {
                    // Fixed station logotype sits in the forward color block.
                    // The aft block stays a large, separately colored quiet field.
                    u=.5f+(u-.30f)*Math.Max(aspect,2.25f);
                }
                else u=.5f+(u-.5f)*aspect;
                if(u<0||u>1)continue;
                art[i]=family switch {
                    0=>StudioFacetedR3.Sample(variant,u,v,phase,rare,narrow),
                    1=>(byte)StudioCeramicR3.Sample(variant,u,v,artSeed,narrow),
                    2=>StudioPixelR3.Sample(variant,u,v,phase,rare,narrow),
                    3=>StudioStationR3.Sample(variant,u,v,phase,rare,narrow||axisLength<10),
                    4=>StudioLaminateR3.Sample(variant,u,v,phase,rare,narrow),
                    5=>StudioTopoR3.Sample(variant,u,v,phase,rare,narrow),
                    6=>StudioInlayR3.Sample(variant,u,v,phase,rare,narrow),
                    7=>StudioOrganicR3.Sample(variant,u,v,phase,rare,narrow),
                    _=>st>=0?StudioDarkStencil.Sample(st,u,v,phase,rare,narrow)
                        :scene>=0?StudioSceneR3.Sample(scene,u,v,phase,rare,(scene==3||scene==7)?compactScene:narrow):StudioTradeR3.Sample(k,u,v,phase,rare,narrow)
                };
                if(family==1)glaze[i]=StudioCeramicR3.GlazeLight(variant,u,v,artSeed,use.Shade[i],narrow);
            }
            var ink=st>=0?StudioDarkStencil.Finishes[st]:default;
            var pal=family switch {
                0=>StudioFacetedR3.Colors[variant], 1=>StudioCeramicR3.Colors[variant],
                2=>StudioPixelR3.Colors[variant], 3=>StudioStationR3.Colors[variant],
                4=>StudioLaminateR3.Colors[variant],5=>StudioTopoR3.Colors[variant],
                6=>StudioInlayR3.Colors[variant],7=>StudioOrganicR3.Colors[variant],
                _=>st>=0?new[]{ink.Body,ink.Cut,ink.Rim,ink.Mark}:scene>=0?StudioSceneR3.Colors[scene]:StudioTradeR3.Colors[k] };
            for(int i=0;i<output.Length;i++)
            {
                if(regions[i]==0)continue;
                int x=i%w,y=h-1-i/w;
                byte role=art[i];
                // Coherent chipped banks with smaller grains. Preserve accent contrast longer.
                float threshold=.14f+.68f*Unit((uint)(x/4+239*(y/3))^0xA53CFE1u)
                    +.18f*Unit((uint)(x+991*y)^0x7C9C03u);
                threshold += role==3?.10f:role==1?.035f:0;
                threshold *= role==3?1.15f:regions[i]==2?.76f:1;
                float wear=state.WearUnits*.000079f;
                bool ceramicClay=family==1&&role==3;
                if(threshold+(family==0||family==1?.095f:0)<wear)
                {
                    materialState[i]=3;
                    output[i]=use.Bare[i];
                    continue;
                }
                bool under=ceramicClay||threshold<wear;
                materialState[i]=(byte)(under?2:1);
                int framed=st>=0?2:1;
                uint rgb=under?(family==0?StudioFacetedR3.Underlayer(variant,wear-threshold>.055f):pal[3])
                    :pal[role==0?regions[i]==3?2:regions[i]==2?framed:0:role];
                float shade=.53f+.105f*use.Shade[i];
                if(family==1&&!under&&glaze[i]>0)shade*=glaze[i];
                float gloss=!under&&role==3&&use.Shade[i]>=5?.045f:0;
                output[i]=new CosmeticPixel(Sat(((rgb>>16)&255)/255f*shade+gloss),
                    Sat(((rgb>>8)&255)/255f*shade+gloss),Sat((rgb&255)/255f*shade+gloss),source[i].A);
                if(!under&&(family==1?role==2:role==3))mark++;
            }
            return output;
        }
        private static int StationLayout(int n,string model)
        {
            bool tiny=model=="10mm_mag_view"||model=="small_smoke"||model=="small_flash";
            return n switch {
                0=>tiny?0:3, // beacon remains whole when little surface is available
                1=>5,       // station marker separated from route by bare rings
                2=>0,       // sonar needs a continuous clear field
                3=>1,       // deliberate bounded instrument panel
                4=>4,       // diagonal approach arrow
                5=>tiny?0:3,// offset cargo direction with independent aft panel
                6=>4,       // step sign follows the diagonal boundary
                _=>1        // polar sign is an inset frame
            };
        }
        // Scene motifs that lose their subject at inventory size.
        public static bool SceneReadabilityHold(string id,string model)
        {
            bool tiny=model=="10mm_mag_view"||model=="small_smoke"||model=="small_flash";
            return id=="scene_whale"&&(model=="pipe"||tiny)
                ||id=="scene_train"&&tiny||id=="scene_night"&&model=="small_flash"
                ||id=="scene_drift"&&model=="10mm_mag_view";
        }
    }
}
