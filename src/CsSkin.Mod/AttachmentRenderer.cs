using System;
using System.Collections.Generic;
using System.Reflection;
using CsSkin.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CsSkin.Mod
{
    internal static class AttachmentRenderer
    {
        private sealed class Slot
        {
            internal bool Innate;
            internal int Index;
            internal string Key="";
            internal Sprite Original=null!,Painted=null!;
            internal Image Normal=null!,Fake=null!;
            internal void Restore()
            {
                // A native update may already have replaced this slot. Never
                // overwrite its newer sprite while releasing an older binding.
                if(Normal!=null && Normal.sprite==Painted)Normal.sprite=Original;
                if(Fake!=null && Fake.sprite==Painted)Fake.sprite=Original;
                SpriteRenderer.Unpin(Key);
            }
        }
        private static readonly Dictionary<GameItem,List<Slot>> slots=new Dictionary<GameItem,List<Slot>>();
        private static readonly Dictionary<int,AttachmentSurface> identities=new Dictionary<int,AttachmentSurface>();
        private static readonly FieldInfo? normal=AccessTools.Field(typeof(GameItemElement),"spriteMods"),fake=AccessTools.Field(typeof(GameItemElement),"fakeSpriteMods"),
            innateNormal=AccessTools.Field(typeof(GameItemElement),"innateSpriteMods"),innateFake=AccessTools.Field(typeof(GameItemElement),"innateFakeSpriteMods");
        private static int warnings;
        internal static void Release(GameItem host,bool? innate=null,int? index=null)
        {
            if(!slots.TryGetValue(host,out var list))return;
            for(int i=list.Count-1;i>=0;i--)
                if((!innate.HasValue || list[i].Innate==innate.Value) && (!index.HasValue || list[i].Index==index.Value))
                {list[i].Restore();list.RemoveAt(i);}
            if(list.Count==0)slots.Remove(host);
        }
        internal static void Clear()
        {
            foreach(var item in new List<GameItem>(slots.Keys))Release(item);
            identities.Clear();
        }
        private static AttachmentSurface? Resolve(Sprite source)
        {
            int id=source.GetInstanceID();
            if(identities.TryGetValue(id,out var found))return found;
            foreach(var profile in AttachmentSurface.RuntimeProfiles)
            {
                if(source.name!=profile.Name || source.rect.width!=profile.Width || source.rect.height!=profile.Height)continue;
                // Verify atlas membership by object identity; source.name alone is
                // unsafe because mods and atlases can contain colliding names.
                if(RenderHandler.LoadFromAtlas(profile.AtlasPath,profile.Name)!=source)continue;
                identities[id]=profile;return profile;
            }
            return null;
        }
        internal static void Apply(GameItemElement host,int index,Sprite original,Vector2 position,int orientation,bool flip,bool innate)
        {
            Release(host,innate,index);
            if(original==null || CoatingEligibility.Category(host)!=CoatingCategory.Firearm)return;
            var state=ModEntry.State(host);
            if(state==null || SkinCatalog.Find(state.SkinId)?.Pool!=Pool.Firearm)return;
            try
            {
                var profile=Resolve(original);if(profile==null)return;
                var a=(innate?innateNormal:normal)?.GetValue(host) as List<TreeNodeRender>;
                var b=(innate?innateFake:fake)?.GetValue(host) as List<TreeNodeRender>;
                if(a==null || b==null || index<0 || index>=a.Count || index>=b.Count)return;
                var first=a[index].image;var second=b[index].image;
                if(first==null || second==null)return;
                var context=new CoatingSurfaceContext(CoatingCategory.Firearm,CoatingSurfaceRole.MountedComponent,profile.AtlasPath,profile.Name,position.x,position.y,orientation,flip);
                var painted=SpriteRenderer.ApplyComponent(host,original,context,out string key);
                if(painted==original)return;
                // Native code already set sizes, transforms, tint, mask and order.
                // Only replace display images; no modifier or attachment save data.
                var slot=new Slot{Innate=innate,Index=index,Key=key,Original=original,Painted=painted,Normal=first,Fake=second};
                SpriteRenderer.Retain(key);
                if(!slots.TryGetValue(host,out var list)){list=new List<Slot>();slots[host]=list;}
                list.Add(slot);first.sprite=painted;second.sprite=painted;
            }
            catch(Exception ex){if(warnings++<10)ModEntry.Warning("Attachment fallback: "+ex.GetType().Name+": "+ex.Message);}
        }
    }
    // The main validation path builds child-inventory overlays directly, rather
    // than going through HandleModSprite. Release retired slots before that pass.
    [HarmonyPatch(typeof(GameItemElement),"ValidateSelectLocked")]
    internal static class AttachmentValidationPatch { static void Prefix(GameItemElement __instance)=>AttachmentRenderer.Release(__instance); }
    [HarmonyPatch(typeof(GameItemElement),"HandleModSprite")]
    internal static class AttachmentRefreshPatch { static void Prefix(GameItemElement __instance)=>AttachmentRenderer.Release(__instance,false); }
    [HarmonyPatch(typeof(GameItemElement),"HandleInnateModSprite")]
    internal static class InnateAttachmentRefreshPatch { static void Prefix(GameItemElement __instance)=>AttachmentRenderer.Release(__instance,true); }
    [HarmonyPatch(typeof(GameItemElement),"UpdateModSprite")]
    internal static class AttachmentPatch
    { static void Postfix(GameItemElement __instance,int __0,Sprite __1,Vector2 __2,int __3,bool __4)=>AttachmentRenderer.Apply(__instance,__0,__1,__2,__3,__4,false); }
    [HarmonyPatch(typeof(GameItemElement),"UpdateInnateModSprite")]
    internal static class InnateAttachmentPatch
    { static void Postfix(GameItemElement __instance,int __0,Sprite __1,Vector2 __2,int __3,bool __4)=>AttachmentRenderer.Apply(__instance,__0,__1,__2,__3,__4,true); }
}
