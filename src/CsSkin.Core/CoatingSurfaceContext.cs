using System;
using System.Globalization;

namespace CsSkin.Core
{
    // This is deliberately separate from the persisted finish-pool enum. Armor
    // has no active allocation or game-tag adapter until the official API exists.
    public enum CoatingCategory { Unsupported, Melee, Firearm, OtherWeapon, Armor }
    public enum CoatingSurfaceRole { Host, MountedComponent }
    public readonly struct CoatingSurfaceContext
    {
        public readonly CoatingCategory Category;
        public readonly CoatingSurfaceRole Role;
        public readonly string Atlas,Name;
        public readonly float OffsetX,OffsetY;
        public readonly int QuarterTurns;
        public readonly bool Flipped;
        public CoatingSurfaceContext(CoatingCategory category,CoatingSurfaceRole role,string atlas,string name,float x=0,float y=0,int turns=0,bool flipped=false)
        {Category=category;Role=role;Atlas=atlas;Name=name;OffsetX=x;OffsetY=y;QuarterTurns=((turns%4)+4)%4;Flipped=flipped;}
        public string CacheIdentity=>((int)Category)+":"+((int)Role)+":"+Atlas+":"+Name+":"+OffsetX.ToString("R",CultureInfo.InvariantCulture)+":"+OffsetY.ToString("R",CultureInfo.InvariantCulture)+":"+QuarterTurns+":"+Flipped;
        // Installed UI places a component by its rotated bounding-box top-left.
        // Source coordinates and output are top-left pixel centers. This does
        // not use the asset's center pivot: UpdateModSprite replaces that pivot.
        public void Map(float x,float y,int width,int height,out float hostX,out float hostY)
        {
            if(Flipped)x=width-x;
            switch(QuarterTurns)
            {
                case 1:hostX=y;hostY=width-x;break;
                case 2:hostX=width-x;hostY=height-y;break;
                case 3:hostX=height-y;hostY=x;break;
                default:hostX=x;hostY=y;break;
            }
            hostX+=OffsetX;hostY-=OffsetY;
        }
    }
}
