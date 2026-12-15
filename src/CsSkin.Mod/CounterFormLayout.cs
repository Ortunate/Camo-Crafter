using System.Collections.Generic;
using CsSkin.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        // Coordinates refer to the printed area inside the native draggable frame.
        private readonly struct FormSlot
        {
            internal readonly string Id;
            internal readonly int X,Y,W,H,Font;
            internal FormSlot(string id,int x,int y,int w,int h,int font)
            { Id=id; X=x; Y=y; W=w; H=h; Font=font; }
        }
        private static readonly FormSlot[] FolderLayout={
            new FormSlot("title",28,15,258,30,17), new FormSlot("stamp",291,17,76,25,14),
            new FormSlot("terms",27,49,342,34,14),
            new FormSlot("before_label",32,86,152,20,13), new FormSlot("after_label",208,86,155,20,13),
            new FormSlot("original",42,107,128,32,0), new FormSlot("finished",215,107,128,32,0),
            new FormSlot("mask",27,148,242,25,14), new FormSlot("instruction",27,148,242,25,13),
            new FormSlot("archive_tab",277,148,92,25,14), new FormSlot("current_tab",256,218,113,30,14),
            new FormSlot("note",27,148,242,25,13), new FormSlot("visit_status",27,49,342,34,14),
            new FormSlot("money",27,179,251,32,13), new FormSlot("net",283,179,86,32,15),
            new FormSlot("sign",27,218,195,30,15), new FormSlot("deliver",27,218,195,30,15),
            new FormSlot("stock",229,218,140,30,13),
            new FormSlot("row0",27,85,341,29,15), new FormSlot("row1",27,117,341,29,15),
            new FormSlot("row2",27,149,341,29,15), new FormSlot("prev",27,185,104,26,13),
            new FormSlot("next",264,185,104,26,13), new FormSlot("appointments",27,218,225,30,14)
        };
        private static readonly FormSlot[] BenchLayout={
            new FormSlot("title",20,11,288,26,18), new FormSlot("finished",75,55,192,48,0),
            new FormSlot("empty_bed",35,55,272,48,16), new FormSlot("mask_label",62,108,252,24,13),
            new FormSlot("visit_status",27,108,287,24,13), new FormSlot("cup",109,139,204,23,14),
            new FormSlot("reserve",109,163,204,21,13), new FormSlot("apply",18,193,192,28,15),
            new FormSlot("cancel",217,193,105,28,13)
        };

        private static bool Workpiece(CustomUIBuilder page,WorkshopTicket ticket,bool stripe,bool before,List<string> retained)
        {
            var original=RenderHandler.LoadFromAtlas(BoxCutterTreatment.Atlas,ticket.Sprite);
            if(original==null)return false;
            var painted=SpriteRenderer.Preview(null,original,ticket.Result(stripe,1),out var key,ticket.Sprite);
            if(key.Length==0)return false;
            retained.Add(key);
            if(before)page.AddImage(original,128,32,"original");
            page.AddImage(painted,before?128:192,before?32:48,"finished");
            return true;
        }

        private static void ShowForm(CustomUIBuilder page,bool bench,bool loaded=false,bool masked=false,FormSlot[]? layout=null,string? texture=null,int pageWidth=490,int pageHeight=306,bool show=true)
        {
            var root=page.Handle.ContentRoot;
            var flow=root.GetComponent<LayoutGroup>();
            if(flow!=null)flow.enabled=false;
            var sheet=new GameObject("Workshop surface",typeof(RectTransform),typeof(Image));
            var surface=(RectTransform)sheet.transform;
            surface.SetParent(root,false);
            surface.anchorMin=Vector2.zero;surface.anchorMax=Vector2.one;
            surface.offsetMin=Vector2.zero;surface.offsetMax=Vector2.zero;
            surface.SetAsFirstSibling();
            var paper=sheet.GetComponent<Image>();
            paper.sprite=CustomUIManager.Instance.GetModSprite(ModEntry.Id,texture??(layout!=null?"workshop_bench":bench?"spray_bench":"workshop_folio"));
            paper.raycastTarget=false;
            int width=layout!=null?pageWidth:bench?342:400,height=layout!=null?pageHeight:bench?232:260;
            // Business desks can be built inside a scrolling column. The note always belongs
            // to the fixed paper, below the draggable title and the native close button.
            var note=new CustomUIBuilder(CustomUIManager.Instance,page.Handle);
            bool hasNote=AddWorkshopNote(note);
            if(hasNote)StyleWorkshopNote(note.Last,width,height);
            // Native Spawn names direct children after the element kind and public control ID.
            // Only address controls built for this state; Get logs a warning for missing controls.
            var slots=layout??(bench?BenchLayout:FolderLayout);
            bool index=texture==null && root.Find("label_stamp")!=null && root.Find("label_before_label")==null;
            if(index)
            {
                Mark(root,25,80,346,132,width,height,new Color32(235,224,199,255));
                for(int i=0;i<3;i++)Mark(root,27,114+32*i,341,1,width,height,new Color32(184,167,140,255));
            }
            if(texture=="desk_album" && root.Find("label_settled")!=null)
                Mark(root,303,173,169,88,width,height,new Color32(232,218,188,255));
            if(bench && loaded)
            {
                Mark(root,79,155,13,4,width,height,new Color32(73,150,141,255));
                Mark(root,82,154,8,1,width,height,new Color32(146,206,184,255));
            }
            if(bench && masked)
            {
                Mark(root,39,110,4,13,width,height,new Color32(180,179,151,255));
                Mark(root,42,110,12,3,width,height,new Color32(219,204,162,255));
                Mark(root,42,120,9,3,width,height,new Color32(145,145,125,255));
            }
            foreach(var slot in slots)
            {
                var rect=(root.Find("label_"+slot.Id) ?? root.Find("button_"+slot.Id) ?? root.Find("image_"+slot.Id)) as RectTransform;
                if(rect==null)continue;

                rect.anchorMin=new Vector2((float)slot.X/width,1f-(float)(slot.Y+slot.H)/height);
                int right=slot.X+slot.W;
                if(hasNote && slot.Y<36)right=Mathf.Min(right,width-35);
                rect.anchorMax=new Vector2((float)right/width,1f-(float)slot.Y/height);
                rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
                if(slot.Id=="body")
                {
                    var scroll=rect.GetComponentInChildren<ScrollRect>(true);
                    if(scroll!=null)FitScrollControls(scroll,slot.W);
                    continue;
                }
                var button=rect.GetComponentInChildren<Button>(true);
                var icon=rect.GetComponent<Image>();
                if(slot.Font==0){if(icon!=null)icon.preserveAspect=true;continue;}
                bool centered=button!=null || slot.Id=="stamp" || slot.Id=="net" || slot.Id=="empty_bed";
                var ink=bench?new Color32(230,235,225,255):new Color32(54,49,40,255);
                if(button!=null)
                {
                    bool primary=slot.Id=="sign" || slot.Id=="deliver" || slot.Id=="apply" || slot.Id=="now" || slot.Id=="later";
                    var face=button.targetGraphic as Image;
                    if(face!=null){face.sprite=null;face.type=Image.Type.Simple;face.color=Color.white;}
                    var colors=button.colors;
                    colors.normalColor=primary?(bench?new Color32(143,76,44,255):new Color32(38,90,80,255)):
                        (bench?new Color32(65,72,74,255):new Color32(111,102,82,255));
                    colors.highlightedColor=Color.Lerp(colors.normalColor,Color.white,.15f);
                    colors.selectedColor=colors.normalColor;
                    colors.pressedColor=Color.Lerp(colors.normalColor,Color.black,.2f);
                    colors.disabledColor=new Color32(100,99,92,255);
                    button.transition=Selectable.Transition.ColorTint;button.colors=colors;
                    ink=new Color32(255,250,235,255);
                }
                if(texture=="desk_album" && (slot.Id=="empty" || slot.Id=="left_label"))ink=new Color32(247,242,215,255);
                if(slot.Id=="visit_status" && !bench)ink=new Color32(134,54,36,255);
                foreach(var t in rect.GetComponentsInChildren<TMP_Text>(true))
                {
                    if(button!=null && t.rectTransform!=rect)Caption(t.rectTransform);
                    t.color=ink;t.enableAutoSizing=true;t.fontSizeMax=slot.Font;t.fontSizeMin=slot.Font-3;
                    t.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
                }
                foreach(var t in rect.GetComponentsInChildren<Text>(true))
                {
                    if(button!=null && t.rectTransform!=rect)Caption(t.rectTransform);
                    t.color=ink;t.resizeTextForBestFit=true;t.resizeTextMaxSize=slot.Font;t.resizeTextMinSize=slot.Font-3;
                    t.alignment=centered?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
                }
            }
            if(show)page.Show();
        }

        private static void StyleWorkshopNote(CustomUIElement note,int width,int height)
        {
            const int w=23,h=24;
            var rect=note.Rect;
            rect.anchorMin=new Vector2((width-30f)/width,1-32f/height);
            rect.anchorMax=new Vector2((width-7f)/width,1-8f/height);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var button=rect.GetComponentInChildren<Button>(true);
            if(button!=null)
            {
                if(button.targetGraphic is Image face){face.sprite=null;face.type=Image.Type.Simple;face.color=Color.white;}
                var colors=button.colors;
                colors.normalColor=new Color32(246,209,125,255);
                colors.highlightedColor=new Color32(255,236,168,255);
                colors.selectedColor=colors.normalColor;
                colors.pressedColor=new Color32(219,171,94,255);
                button.transition=Selectable.Transition.ColorTint;
                button.colors=colors;
            }
            if(note.text!=null)
            {
                var t=note.text;
                if(t.rectTransform!=rect)
                {
                    t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;
                    t.rectTransform.offsetMin=new Vector2(1,1);t.rectTransform.offsetMax=new Vector2(-1,-2);
                }
                t.enableAutoSizing=false;t.fontSize=17;t.alignment=TextAlignmentOptions.Center;
                t.color=new Color32(55,55,40,255);
            }
            // A strip of turquoise tape and a turned corner. These details never receive clicks.
            Mark(rect,5,0,13,3,w,h,new Color32(52,117,107,255));
            for(int i=0;i<5;i++)Mark(rect,w-1-i,h-5+i,i+1,1,w,h,new Color32(167,114,62,255));
        }

        private static void Mark(RectTransform parent,int x,int y,int w,int h,int width,int height,Color32 color)
        {
            var mark=new GameObject("Surface detail",typeof(RectTransform),typeof(Image));
            var rect=(RectTransform)mark.transform;
            rect.SetParent(parent,false);
            // Decorations never take input. Labels and click targets stay above them.
            int index=1;
            while(index<parent.childCount-1 && parent.GetChild(index).name=="Surface detail")index++;
            rect.SetSiblingIndex(index);
            rect.anchorMin=new Vector2((float)x/width,1f-(float)(y+h)/height);
            rect.anchorMax=new Vector2((float)(x+w)/width,1f-(float)y/height);
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            var image=mark.GetComponent<Image>();image.color=color;image.raycastTarget=false;
        }

        private static void Caption(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(6,3);rect.offsetMax=new Vector2(-6,-3);
        }
    }
}

