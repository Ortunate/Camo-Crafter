using System;

namespace CsSkin.Core
{
    // Authored against installed source sprites. Grip/fore-end masks are specific
    // to each source; the visible lower frame is not confused with the barrel.
    public sealed class FirearmSurface
    {
        public readonly string Name,Atlas;
        public readonly int Width,Height,StripeY,PanelStart,PanelEnd;
        private FirearmSurface(string name,int width,string atlas,int stripe,int panelStart,int panelEnd)
        {Name=name;Width=width;Height=48;Atlas="Items/"+atlas;StripeY=stripe;PanelStart=panelStart;PanelEnd=panelEnd;}
        public static readonly FirearmSurface[] All={
            new FirearmSurface("revolver",64,"items_weapons_ranged_energy",12,22,31),
            new FirearmSurface("handmade_pistol",64,"items_weapons_ranged_energy",13,35,49),
            new FirearmSurface("heavy_handmade_pistol",64,"items_weapons_ranged_energy",16,35,48),
            new FirearmSurface("printed_gun",64,"items_weapons_ranged_energy",17,43,54),
            new FirearmSurface("glock_receiver",64,"items_weapons_ranged_energy",15,35,49),
            new FirearmSurface("heavy_smg",112,"items_weapons_ranged_antique",16,39,56),
            new FirearmSurface("shotgun",112,"items_weapons_ranged_antique",14,29,44)
        };
        public static FirearmSurface? Find(string? name,string? atlas,int width,int height)
        {foreach(var p in All)if(p.Name==name&&p.Atlas==atlas&&p.Width==width&&p.Height==height)return p;return null;}
        private static CosmeticPixel RGB(int r,int g,int b,float a=1)=>new CosmeticPixel(r/255f,g/255f,b/255f,a);
        private static readonly int[,] Swatches={
            {41,34,52,0},{47,43,58,1},{55,53,65,2},{57,57,71,2},
            {68,70,76,3},{83,88,91,4},{95,104,104,4},{136,148,138,5},
            {69,57,67,2},{100,83,85,3},{121,116,110,4},{168,174,165,5},
            // Default removal of old pigment; authored receiver details below
            // retain separate structural shades without retaining source hue.
            {116,49,59,3},{156,55,56,3},{169,104,71,3},{74,47,56,3},
            {100,52,59,3},{133,55,55,3},{155,74,61,3},{122,176,83,3},{84,129,0,4}
        };
        private static readonly CosmeticPixel[] Metal={RGB(36,38,46),RGB(45,50,59),RGB(61,70,81),RGB(87,101,112),RGB(123,141,151),RGB(164,180,185)};
        private static readonly CosmeticPixel[] Polymer={RGB(35,36,42),RGB(43,44,51),RGB(53,55,63),RGB(72,76,84),RGB(94,101,108),RGB(123,132,138)};
        private bool Grip(int x,int y)
        {
            switch(Name)
            {
                case "revolver": return y>=24 && x<=18;
                case "heavy_smg": return (y>=27 && x<=30) || (x>=65 && y>=18 && y<=25);
                case "shotgun": return (y>=25 && x<=25) || (x>=48 && x<=81 && y>=19 && y<=26);
                case "heavy_handmade_pistol": return y>=25 && x<=28;
                default: return y>=22 && x<=22;
            }
        }
        private bool Mechanism(int x,int y)
        {
            // Raised sights, top surfaces and muzzle exteriors receive paint.
            // Ink and source shading still define cavities and their lighting.
            // Only the moving trigger/interior is bare. The old larger rectangles
            // swallowed parts of the guard and gave different guns inconsistent rims.
            switch(Name)
            {
                case "revolver": return x>=22 && x<=28 && y>=24 && y<=27;
                case "heavy_smg": return x>=30 && x<=34 && y>=28 && y<=30;
                case "shotgun": return x>=28 && x<=33 && y>=25 && y<=28;
                case "printed_gun": return x>=22 && x<=26 && y>=20 && y<=23;
                case "handmade_pistol": return x>=23 && x<=27 && y>=18 && y<=20;
                case "heavy_handmade_pistol": return x>=21 && x<=25 && y>=24 && y<=27;
                default:return x>=24 && x<=29 && y>=23 && y<=26;
            }
        }
        private byte DetailShade(CosmeticPixel c,int x,int y)
        {
            // Three luminous source inserts need a distinct coating value; merely
            // normalizing their green to the body shade made them disappear.
            if(Name=="revolver" && y==9 && (x==52 || x==55 || x==58) && c.G>c.R*1.4f && c.G>c.B*1.4f)return 5;
            bool area=Name=="glock_receiver"?x>=9 && x<=31 && y>=12 && y<=17:
                Name=="heavy_smg"?x>=7 && x<=35 && y>=9 && y<=21:
                Name=="shotgun"?x>=12 && x<=51 && y>=10 && y<=21:false;
            if(!area)return 0;
            int r=(int)Math.Round(c.R*255),g=(int)Math.Round(c.G*255),b=(int)Math.Round(c.B*255);
            // Recover the original blocks/line mask, not their red/orange hue.
            // Low tails, midtone inserts and bright edges keep distinct values.
            if((r==74 && g==47 && b==56) || (r==100 && g==52 && b==59) || (r==116 && g==49 && b==59))return 2;
            if((r==133 && g==55 && b==55) || (r==156 && g==55 && b==56))return 4;
            if((r==169 && g==104 && b==71) || (r==155 && g==74 && b==61))return 5;
            return 0;
        }
        private bool InteriorSeam(int x,int y)
        {
            // Interior horizontal grooves only. Exterior ink, receiver cavities,
            // trigger voids and the raised sight silhouettes remain separate.
            switch(Name)
            {
                case "glock_receiver":return y==14 && x>=7 && x<=58;
                case "handmade_pistol":return y==12 && x>=7 && x<=51;
                case "heavy_handmade_pistol":return y==20 && x>=8 && x<=33;
                case "printed_gun":return y==14 && x>=7 && x<=57;
                case "revolver":return y==13 && x>=38 && x<=60;
                case "heavy_smg":return (y==15 && x>=7 && x<=60) || ((y==12 || y==14) && x>=65 && x<=106);
                case "shotgun":return (y==13 || y==14) && x>=53 && x<=106;
                default:return false;
            }
        }
        private bool Guard(int x,int y)
        {
            // Authored guard envelopes override the grip boundary, especially on
            // the heavy handmade pistol. Source alpha and ink still define its shape.
            switch(Name)
            {
                case "revolver": return x>=20 && x<=38 && y>=23 && y<=32;
                case "heavy_smg": return x>=29 && x<=41 && y>=27 && y<=36;
                case "shotgun": return x>=27 && x<=39 && y>=24 && y<=32;
                case "printed_gun": return x>=20 && x<=32 && y>=19 && y<=27;
                case "handmade_pistol": return x>=21 && x<=32 && y>=17 && y<=24;
                case "heavy_handmade_pistol": return x>=19 && x<=31 && y>=23 && y<=31;
                default:return x>=22 && x<=34 && y>=22 && y<=30;
            }
        }
        public sealed class Surface
        {
            public readonly CosmeticPixel[] Substrate;
            // 0 padding, 1 structural ink/recess, 2 main body, 3 secondary grip,
            // 4 bare trigger mechanisms, 5 coated interior groove. Detail shades
            // identify source markings, including the revolver's three inserts.
            public readonly byte[] Regions,Shades,Details;
            internal Surface(CosmeticPixel[] p,byte[] r,byte[] s,byte[] d){Substrate=p;Regions=r;Shades=s;Details=d;}
        }
        public Surface Prepare(CosmeticPixel[] source)
        {
            if(source.Length!=Width*Height)throw new ArgumentException("Unexpected firearm source dimensions.");
            var pixels=(CosmeticPixel[])source.Clone();var regions=new byte[source.Length];var shades=new byte[source.Length];var details=new byte[source.Length];
            for(int i=0;i<source.Length;i++)
            {
                var c=source[i];if(c.A<.5f)continue;
                int x=i%Width,y=Height-1-i/Width;float best=float.MaxValue;byte shade=0;
                for(int j=0;j<Swatches.GetLength(0);j++)
                {
                    float r=c.R*255-Swatches[j,0],g=c.G*255-Swatches[j,1],b=c.B*255-Swatches[j,2],d=r*r+g*g+b*b;
                    if(d<best){best=d;shade=(byte)Swatches[j,3];}
                }
                details[i]=DetailShade(c,x,y);
                if(details[i]!=0)shade=details[i];
                bool grip=Grip(x,y) && !Guard(x,y),bare=Mechanism(x,y);
                regions[i]=(byte)(shade<=1?(InteriorSeam(x,y)?5:1):bare?4:grip?3:2);shades[i]=shade;
                var neutral=(grip || Name=="printed_gun"?Polymer:Metal)[shade];
                pixels[i]=new CosmeticPixel(neutral.R,neutral.G,neutral.B,c.A);
            }
            return new Surface(pixels,regions,shades,details);
        }
        private static float Hash(uint seed,int x,int y){unchecked{uint n=seed^(uint)x*73856093u^(uint)y*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return (n&65535)/65535f;}}
        private static float Field(uint seed,float x,float y)
        {int a=(int)Math.Floor(x),b=(int)Math.Floor(y);float u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);return (Hash(seed,a,b)*(1-u)+Hash(seed,a+1,b)*u)*(1-v)+(Hash(seed,a,b+1)*(1-u)+Hash(seed,a+1,b+1)*u)*v;}
        private static CosmeticPixel Mix(CosmeticPixel a,CosmeticPixel b,float t)=>new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t);
        private bool Accent(int x,int y,bool grip)
        {
            // Existing receiver markings carry these designs. Additional stripes
            // on the same guns produced tightly packed parallel lines.
            if(Name=="glock_receiver" || Name=="heavy_smg" || Name=="shotgun")return false;
            if(!grip)return y==StripeY || (x>=PanelStart && x<=PanelStart+1 && y>=StripeY-4 && y<=StripeY);
            return y==21; // Coordinated fore-end stripe on long guns.
        }
        private static byte CoatingGroup(byte region)=>region==5?(byte)2:region;
        public CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state)=>Render(Prepare(source),state);
        public CosmeticPixel[] Render(Surface surface,ItemSkinState state,CosmeticPixel? solid=null)
        {
            var output=(CosmeticPixel[])surface.Substrate.Clone();
            var tint=Name==MeshPalette.Sprite ? state.Tint : MeshTint.Standard;
            for(int i=0;i<output.Length;i++)
            {
                byte region=surface.Regions[i];if(region!=2 && region!=3 && region!=5)continue;
                int x=i%Width,y=Height-1-i/Width;bool grip=region==3;
                byte group=CoatingGroup(region);
                bool edge=x==0 || x==Width-1 || y==0 || y==Height-1 || CoatingGroup(surface.Regions[i-1])!=group || CoatingGroup(surface.Regions[i+1])!=group || CoatingGroup(surface.Regions[i-Width])!=group || CoatingGroup(surface.Regions[i+Width])!=group;
                float threshold=.08f+.82f*Field(state.Seed,x/5f,y/3f)+.10f*Hash(state.Seed^0xA511E9B3u,x,y);
                if(edge)threshold*=.48f;
                if(threshold<state.WearUnits/10000f*.90f)continue;
                CosmeticPixel paint;
                if(solid.HasValue)paint=solid.Value;
                else
                {
                    bool panel=!grip && x>=PanelStart && x<=PanelEnd && y>=7 && y<=StripeY+2;
                    bool accent=state.SkinId=="redline" && Name=="handmade_pistol"?!grip && y==StripeY:Accent(x,y,grip);
                    paint=FirearmPigments.Sample(state.SkinId,state.Seed,x,y,grip,panel,accent,tint);
                }
                if(!solid.HasValue && surface.Details[i]!=0)
                {
                    // An original source detail keeps its silhouette in every
                    // finish, instead of being swallowed by the body pattern.
                    bool warmPanel=state.SkinId=="elite" && x>=PanelStart && x<=PanelEnd && y>=7 && y<=StripeY+2;
                    paint=state.SkinId=="elite"?(warmPanel?RGB(71,66,55):RGB(192,156,94)):
                        state.SkinId=="redline"?RGB(173,48,53):tint==MeshTint.Dark?RGB(147,155,127):
                        tint==MeshTint.Light?RGB(207,190,143):RGB(173,163,117);
                }
                // Source recesses remain darker than their painted surroundings,
                // but inherit the finish palette instead of forming black rails.
                byte shade=surface.Shades[i];float light=shade==0?.55f:shade==1?.67f:shade==2?.72f:shade==3?1:shade==4?1.15f:1.3f;
                // Keep even the low end of a Mesh marking above the camouflage
                // mids, rather than reversing a bright source line into black.
                if(!solid.HasValue && state.SkinId=="mesh" && surface.Details[i]==2)light=1.05f;
                output[i]=new CosmeticPixel(Math.Min(1,paint.R*light),Math.Min(1,paint.G*light),Math.Min(1,paint.B*light),surface.Substrate[i].A);
            }
            return output;
        }
    }
}
