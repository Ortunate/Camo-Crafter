using System;
using System.Collections.Generic;

namespace CsSkin.Core
{
    // Native sprite coordinates, authored against the installed atlas exports.
    // Coordinates are top-left; no copyrighted source pixels are embedded here.
    public sealed class WeaponFinish
    {
        public readonly string Name,Atlas;
        public readonly int Width,Height,X,Y,W,H,LineY,PanelX;
        public WeaponFinish(string name,string atlas,int width,int height,int x,int y,int w,int h,int lineY,int panelX)
        { Name=name; Atlas="Items/"+atlas; Width=width; Height=height; X=x; Y=y; W=w; H=h; LineY=lineY; PanelX=panelX; }
        public static readonly WeaponFinish[] All={
            new WeaponFinish("handmade_pistol","items_weapons_ranged_energy",64,48,4,4,55,13,14,43),
            new WeaponFinish("heavy_handmade_pistol","items_weapons_ranged_energy",64,48,5,5,55,17,18,40),
            new WeaponFinish("printed_gun","items_weapons_ranged_energy",64,48,4,6,57,10,12,46),
            new WeaponFinish("glock_receiver","items_weapons_ranged_energy",64,48,7,6,54,13,16,44),
            new WeaponFinish("revolver","items_weapons_ranged_energy",64,48,16,7,47,16,13,40),
            new WeaponFinish("heavy_smg","items_weapons_ranged_antique",112,48,6,5,101,19,15,51),
            new WeaponFinish("shotgun","items_weapons_ranged_antique",112,48,8,5,98,17,13,36),
            new WeaponFinish("stun_gun","items_weapons_ranged_energy",64,48,8,4,51,18,14,43),
            new WeaponFinish("combat_knife_2","items_weapons_melee",80,16,26,2,53,12,10,48),
            new WeaponFinish("combat_machete","items_weapons_melee",144,16,42,2,100,12,10,82),
            new WeaponFinish("skinning_knife","items_weapons_melee",64,16,30,2,32,11,10,44),
            new WeaponFinish("kitchen_knife","items_weapons_melee",80,16,33,3,43,10,10,52),
            new WeaponFinish("kitchen_cleaver","items_weapons_melee",80,32,34,3,42,23,18,56),
            new WeaponFinish("glass_shard_shiv","items_weapons_melee",48,16,29,6,17,7,10,36),
            new WeaponFinish("box_cutter","items_weapons_melee",64,16,6,4,32,8,10,25),
            new WeaponFinish("hatchet","items_weapons_melee",64,32,36,4,23,24,18,48),
            new WeaponFinish("crowbar","items_weapons_melee",96,16,17,3,61,10,9,58),
            new WeaponFinish("pipe","items_weapons_melee",80,32,5,3,51,9,8,38),
            new WeaponFinish("stun_baton","items_weapons_melee",96,16,25,4,47,8,9,53),
            new WeaponFinish("tazer","items_sec",32,48,9,14,14,12,22,17),
            new WeaponFinish("small_smoke","itematlas",16,32,3,10,9,18,22,8),
            new WeaponFinish("small_flash","itematlas",16,32,3,9,9,19,21,8),
            new WeaponFinish("c4","itematlas",48,48,3,28,40,12,34,29)
        };
        public static WeaponFinish? Find(string? name,string? atlas,int width,int height)
        { foreach(var p in All) if(p.Name==name && p.Atlas==atlas && p.Width==width && p.Height==height) return p; return null; }
        private static float Hash(uint seed,int x,int y)
        { unchecked { uint n=seed^(uint)x*73856093u^(uint)y*19349663u; n^=n>>16; n*=0x7feb352du; n^=n>>15; return (n&65535)/65535f; } }
        private static CosmeticPixel Color(float r,float g,float b) => new CosmeticPixel(r,g,b);
        private static CosmeticPixel Lerp(CosmeticPixel a,CosmeticPixel b,float t,float alpha)
        { t=Math.Max(0,Math.Min(1,t)); return new CosmeticPixel(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t,alpha); }
        public CosmeticPixel[] Render(CosmeticPixel[] source,ItemSkinState state)
        {
            var result=(CosmeticPixel[])source.Clone();
            for(int y=Y;y<Y+H;y++) for(int x=X;x<X+W;x++)
            {
                int at=(Height-1-y)*Width+x; var s=source[at];
                float lum=s.R*.299f+s.G*.587f+s.B*.114f;
                // Transparent atlas padding, dark ink, controls and specular details survive.
                if(s.A<.5f || lum<.17f || (s.G>s.R*1.4f && s.G>s.B*1.4f)) continue;
                if(x==0 || y==0 || x==Width-1 || y==Height-1 || source[at-1].A<.5f || source[at+1].A<.5f || source[at-Width].A<.5f || source[at+Width].A<.5f) continue;
                float u=(x-X)/(float)Math.Max(1,W-1),v=(y-Y)/(float)Math.Max(1,H-1);
                float broad=Hash(state.Seed,x/4,y/3),fine=Hash(state.Seed^0xA511E9B3u,x,y);
                bool rim=x-X<2 || X+W-x<=2 || y-Y<2 || Y+H-y<=2;
                float damage=.12f+.60f*broad+.28f*fine;
                if(rim) damage*=.48f;
                if(damage<state.WearUnits/10000f*.82f) continue;
                CosmeticPixel paint;
                switch(state.SkinId)
                {
                    case "redline":
                        paint=Math.Abs(y-LineY)<=1 || (x==X+W/3 && y>=LineY-3 && y<=LineY) ? Color(.78f,.16f,.18f):Color(.29f,.32f,.36f); break;
                    case "elite":
                        paint=(x>=PanelX && x<PanelX+Math.Max(3,W/7) && y<Y+H-2) || (y==LineY && x<X+W/2) ? Color(.75f,.57f,.30f):Color(.29f,.33f,.37f); break;
                    case "mesh":
                        int grid=(x+y*2+(int)(state.Seed%5))%8;
                        paint=grid<2 || (x-y*2+256)%9<2 ? Color(.34f,.39f,.25f):Color(.62f,.63f,.43f); break;
                    case "fade":
                        paint=u<.48f?Lerp(Color(.88f,.66f,.27f),Color(.80f,.32f,.45f),u/.48f,1):Lerp(Color(.80f,.32f,.45f),Color(.45f,.32f,.72f),(u-.48f)/.52f,1); break;
                    case "sapphire":
                        float facet=((x/7+y/3)%3)/2f;
                        paint=Lerp(Color(.16f,.25f,.53f),Color(.34f,.65f,.84f),.2f+.5f*facet+.2f*(1-v),1); break;
                    case "rust": paint=Lerp(Color(.36f,.24f,.18f),Color(.68f,.42f,.25f),broad,1); break;
                    case "sand": paint=Color(.72f,.65f,.47f); break;
                    case "navy": paint=Color(.24f,.39f,.58f); break;
                    default: paint=Math.Abs(y-LineY)<=2 ? Color(.88f,.42f,.16f):Color(.30f,.34f,.36f); break;
                }
                // Small palette steps keep the game's pixel-art shading, with readable color
                // on dark metal rather than using luminance as a paint-opacity mask.
                float shade=lum<.21f?.52f:lum<.29f?.72f:lum<.40f?.90f:lum<.60f?1.04f:1.18f;
                var tinted=Color(Math.Min(1,paint.R*shade),Math.Min(1,paint.G*shade),Math.Min(1,paint.B*shade));
                result[at]=Lerp(s,tinted,.9f,s.A);
            }
            return result;
        }
    }
}
