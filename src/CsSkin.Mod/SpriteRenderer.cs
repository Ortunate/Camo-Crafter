using System;
using System.Collections.Generic;
using CsSkin.Core;
using HarmonyLib;
using UnityEngine;

namespace CsSkin.Mod
{
    internal static class SpriteRenderer
    {
        private sealed class Entry
        {
            internal Sprite Sprite=null!;
            internal long Bytes,LastUse;
            internal int Users;
        }
        private sealed class Binding
        {
            internal string State="";
            internal readonly HashSet<string> Keys=new HashSet<string>();
        }
        private static readonly Dictionary<string,Entry> cache=new Dictionary<string,Entry>();
        private static readonly Dictionary<GameItem,Binding> bindings=new Dictionary<GameItem,Binding>();
        private static readonly HashSet<int> failed=new HashSet<int>();
        private static long bytes,clock;
        private static int diagnosticCount;
        private static bool disabled;
        internal static void Enable() => disabled=false;
        internal static void Disable()
        {
            disabled=true;
            // Remove generated sprites from live views before destroying owned textures.
            foreach(var item in new List<GameItem>(bindings.Keys))
            {
                item.SetSprite(item.spriteAtlasPath,item.spritePath);
                item.Validate();
            }
            Clear();
        }
        internal static void Clear()
        {
            AttachmentRenderer.Clear();
            foreach(var entry in cache.Values) Destroy(entry);
            cache.Clear(); bindings.Clear(); failed.Clear(); bytes=0;
        }
        private static void Destroy(Entry entry) { UnityEngine.Object.Destroy(entry.Sprite.texture); UnityEngine.Object.Destroy(entry.Sprite); }
        internal static void Release(GameItem item)
        {
            AttachmentRenderer.Release(item);
            if(!bindings.TryGetValue(item,out var binding)) return;
            foreach(var key in binding.Keys) if(cache.TryGetValue(key,out var entry)) entry.Users--;
            bindings.Remove(item);
            Trim();
        }
        private static void Trim(long reserve=0)
        {
            long budget=(long)Settings.CacheMegabytes*1024*1024;
            while(bytes+reserve>budget)
            {
                string? oldest=null; long age=long.MaxValue;
                foreach(var pair in cache) if(pair.Value.Users==0 && pair.Value.LastUse<age) { oldest=pair.Key; age=pair.Value.LastUse; }
                if(oldest==null) break;
                var entry=cache[oldest]; bytes-=entry.Bytes; cache.Remove(oldest); Destroy(entry);
            }
        }
        private static void Bind(GameItem item,string state,string key,Entry entry)
        {
            bindings.TryGetValue(item,out var binding);
            if(binding==null) { binding=new Binding {State=state}; bindings[item]=binding; }
            if(binding.Keys.Add(key)) entry.Users++;
            entry.LastUse=++clock;
        }
        internal static void Retain(string key) { if(cache.TryGetValue(key,out var e)){e.Users++;e.LastUse=++clock;} }
        internal static void Unpin(string key) { if(cache.TryGetValue(key,out var e))e.Users--; }
        internal static Sprite Apply(GameItem item,Sprite original) => Apply(item,original,null,out _);
        internal static Sprite ApplyComponent(GameItem item,Sprite original,CoatingSurfaceContext context,out string key) => Apply(item,original,context,out key);
        // A customer ticket keeps its cutter in customer custody. Its preview uses the same native atlas.
        internal static Sprite Preview(GameItem? item,Sprite original,ItemSkinState draft,out string key,string? ticketSprite=null)
        {
            var sprite=Apply(item,original,null,out key,draft,ticketSprite);
            if(sprite!=original) Retain(key);
            else key="";
            return sprite;
        }
        private static Sprite Apply(GameItem? item,Sprite original,CoatingSurfaceContext? context,out string key,ItemSkinState? draft=null,string? ticketSprite=null)
        {
            key="";
            bool bindHost = !context.HasValue && draft==null && item!=null;
            var state=draft ?? (item==null ? null : ModEntry.State(item));
            if(disabled || original==null || state==null || SkinCatalog.Find(state.SkinId)==null) { if(bindHost)Release(item!); return original!; }
            string name=item?.spritePath ?? ticketSprite ?? BoxCutterTreatment.SpriteName;
            string atlas=item?.spriteAtlasPath ?? (Array.Find(WeaponFinish.All,entry=>entry.Name==name)?.Atlas ?? BoxCutterTreatment.Atlas);
            string encoded=state.Encode();key=original.GetInstanceID()+":"+PatternRenderer.Version+":"+(context.HasValue?context.Value.CacheIdentity:atlas+":"+name)+":"+encoded;
            if(bindHost && bindings.TryGetValue(item!,out var prior) && prior.State!=encoded) Release(item!);
            if(cache.TryGetValue(key,out var ready)) { if(bindHost)Bind(item!,encoded,key,ready); return ready.Sprite; }
            if(failed.Contains(original.GetInstanceID())) return original;
            Texture2D? output=null;
            try
            {
                int w=(int)original.rect.width,h=(int)original.rect.height;
                long required=(long)w*h*4;
                Trim(required);
                // Never destroy a referenced sprite to satisfy the cache budget.
                // Use the source temporarily and retry on the next sprite resolution.
                if(bytes+required>(long)Settings.CacheMegabytes*1024*1024) return original;
                var source=ReadSprite(original,w,h);
                var pixels=context.HasValue?PatternRenderer.Render(source,w,h,state,context.Value):PatternRenderer.Render(source,w,h,state,name,atlas);
                var colors=new Color[pixels.Length]; int changed=0;
                for(int i=0;i<pixels.Length;i++)
                {
                    var p=pixels[i]; var s=source[i]; colors[i]=new Color(p.R,p.G,p.B,p.A);
                    if(p.R!=s.R || p.G!=s.G || p.B!=s.B) changed++;
                }
                if(state.SkinId==BoxCutterTreatment.Finish && changed==0) return original;
                output=new Texture2D(w,h,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                output.SetPixels(colors); output.Apply(false,true);
                var sprite=Sprite.Create(output,new Rect(0,0,w,h),new Vector2(original.pivot.x/w,original.pivot.y/h),original.pixelsPerUnit,0,SpriteMeshType.FullRect,original.border);
                var entry=new Entry {Sprite=sprite,Bytes=(long)w*h*4};
                cache.Add(key,entry); bytes+=entry.Bytes;
                if(bindHost)Bind(item!,encoded,key,entry);
                entry.LastUse=++clock;
                if(Settings.Logging && diagnosticCount++<200) ModEntry.Log("Render: "+name+" state="+encoded+" size="+w+"x"+h+" changedPixels="+changed+" cacheBytes="+bytes);
                return sprite;
            }
            catch(Exception ex)
            {
                if(output!=null) UnityEngine.Object.Destroy(output);
                failed.Add(original.GetInstanceID());
                ModEntry.Warning("Sprite fallback: item="+name+" state="+encoded+" source="+original.name+" error="+ex.GetType().Name+": "+ex.Message);
                return original;
            }
        }
        internal static CosmeticPixel[] ReadSprite(Sprite sprite,int width,int height)
        {
            // Reconstruct the logical sprite from mesh UVs, including trimmed/rotated atlas entries.
            var texture=sprite.texture; var uv=sprite.uv; var vertices=sprite.vertices; var triangles=sprite.triangles;
            float minU=1,minV=1,maxU=0,maxV=0;
            foreach(var point in uv) { minU=Math.Min(minU,point.x); minV=Math.Min(minV,point.y); maxU=Math.Max(maxU,point.x); maxV=Math.Max(maxV,point.y); }
            int left=Math.Max(0,(int)Math.Floor(minU*texture.width)),bottom=Math.Max(0,(int)Math.Floor(minV*texture.height));
            int rw=Math.Min(texture.width,(int)Math.Ceiling(maxU*texture.width))-left,rh=Math.Min(texture.height,(int)Math.Ceiling(maxV*texture.height))-bottom;
            if(rw<=0 || rh<=0) throw new InvalidOperationException("Empty sprite UV bounds.");
            Color[] crop;
            if(texture.isReadable) crop=texture.GetPixels(left,bottom,rw,rh);
            else
            {
                var previous=RenderTexture.active;
                var temporary=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32);
                Texture2D? readable=null;
                try { Graphics.Blit(texture,temporary); RenderTexture.active=temporary; readable=new Texture2D(rw,rh,TextureFormat.RGBA32,false); readable.ReadPixels(new Rect(left,bottom,rw,rh),0,0); readable.Apply(); crop=readable.GetPixels(); }
                finally { RenderTexture.active=previous; RenderTexture.ReleaseTemporary(temporary); if(readable!=null) UnityEngine.Object.Destroy(readable); }
            }
            var result=new CosmeticPixel[checked(width*height)];
            for(int i=0;i<triangles.Length;i+=3)
            {
                int ia=triangles[i],ib=triangles[i+1],ic=triangles[i+2];
                var a=vertices[ia]*sprite.pixelsPerUnit+sprite.pivot; var b=vertices[ib]*sprite.pixelsPerUnit+sprite.pivot; var c=vertices[ic]*sprite.pixelsPerUnit+sprite.pivot;
                float denominator=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
                if(Math.Abs(denominator)<.00001f) continue;
                int x0=Math.Max(0,(int)Math.Floor(Math.Min(a.x,Math.Min(b.x,c.x)))),x1=Math.Min(width-1,(int)Math.Ceiling(Math.Max(a.x,Math.Max(b.x,c.x))));
                int y0=Math.Max(0,(int)Math.Floor(Math.Min(a.y,Math.Min(b.y,c.y)))),y1=Math.Min(height-1,(int)Math.Ceiling(Math.Max(a.y,Math.Max(b.y,c.y))));
                for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                {
                    float wa=((b.y-c.y)*(x+.5f-c.x)+(c.x-b.x)*(y+.5f-c.y))/denominator;
                    float wb=((c.y-a.y)*(x+.5f-c.x)+(a.x-c.x)*(y+.5f-c.y))/denominator,wc=1-wa-wb;
                    if(wa<-.0001f || wb<-.0001f || wc<-.0001f) continue;
                    var coord=uv[ia]*wa+uv[ib]*wb+uv[ic]*wc;
                    int sx=Math.Max(0,Math.Min(rw-1,(int)Math.Floor(coord.x*texture.width)-left)),sy=Math.Max(0,Math.Min(rh-1,(int)Math.Floor(coord.y*texture.height)-bottom));
                    var pixel=crop[sy*rw+sx]; result[y*width+x]=new CosmeticPixel(pixel.r,pixel.g,pixel.b,pixel.a);
                }
            }
            return result;
        }
    }
    [HarmonyPatch(typeof(GameItemElement),"ResolveItemSprite")]
    internal static class SpritePatch { static void Postfix(GameItemElement __instance,ref Sprite __result) { __result=SpriteRenderer.Apply(__instance,__result); } }
    [HarmonyPatch(typeof(GameItemElement),"ApplyAnimationFrame")]
    internal static class FramePatch { static void Prefix(GameItemElement __instance,ref Sprite __0) { __0=SpriteRenderer.Apply(__instance,__0); } }
}
