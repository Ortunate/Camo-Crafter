using System.Collections.Generic;
using System.Linq;
using CsSkin.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static float wholesaleOffset;
        private static float? fittingTop;
        static partial void RebuildDeskContent(CustomUIWindow owner,ref CustomUIBuilder builder,bool keepTrack)
        {
            var root=owner.ContentRoot;
            var body=keepTrack?root.Find("label_body"):null;
            var scroll=body!=null?body.GetComponentInChildren<ScrollRect>(true):null;
            if(scroll!=null && scroll.content!=null && scroll.viewport!=null)
            {
                // The native thumb and its input handlers stay attached. Only the obsolete rows retire.
                wholesaleOffset=scroll.content.anchoredPosition.y;
                var line=scroll.content.Find("label_line_section") as RectTransform;
                fittingTop=null;
                if(line!=null)
                {
                    float top=RowTop(scroll,line);
                    if(top>=-line.rect.height-40 && top<scroll.viewport.rect.height)fittingTop=top;
                }
                scroll.StopMovement();
                CustomUIBuilder.ClearContainer(scroll.content);
                for(int i=root.childCount-1;i>=0;i--)
                {
                    var old=root.GetChild(i);
                    if(old==body)continue;
                    old.gameObject.SetActive(false);
                    old.SetParent(null,false);
                    UnityEngine.Object.Destroy(old.gameObject);
                }
            }
            else CustomUIBuilder.ClearContainer(root);
            builder=new CustomUIBuilder(CustomUIManager.Instance,owner);
        }
        private static float RowTop(ScrollRect scroll,RectTransform row)=>
            scroll.viewport.rect.yMax-scroll.viewport.InverseTransformPoint(row.TransformPoint(new Vector3(0,row.rect.yMax))).y;
        static partial void BeginWholesaleRows(ref CustomUIBuilder b)
        {
            var root=b.Handle.ContentRoot;
            var body=root.Find("label_body");
            if(body==null)
            {
                wholesaleOffset=0;fittingTop=null;
                b.BeginScroll(252);
                return;
            }
            var scroll=body.GetComponentInChildren<ScrollRect>(true);
            b=new CustomUIBuilder(CustomUIManager.Instance,b.Handle,scroll.content);
        }
        static partial void ReadEnamelOffset(CustomUIWindow? window,ref float offset)
        {
            if(window==null || !window.IsAlive || !window.IsVisible)return;
            var scroll=window.ContentRoot.GetComponentInChildren<ScrollRect>(true);
            if(scroll==null || scroll.content==null || scroll.viewport==null)return;
            offset=(1-Mathf.Clamp01(scroll.verticalNormalizedPosition))*Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height);
        }
        static partial void RestoreEnamelOffset(CustomUIWindow window,float offset)
        {
            var scroll=window.ContentRoot.GetComponentInChildren<ScrollRect>(true);
            if(scroll==null || scroll.content==null || scroll.viewport==null)return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(window.ContentRoot);
            float range=scroll.content.rect.height-scroll.viewport.rect.height;
            scroll.StopMovement();
            scroll.verticalNormalizedPosition=range>0?1-Mathf.Clamp01(offset/range):1;
        }
        static partial void BusinessSpecimen(CustomUIBuilder b,List<string> retained,string specimen,ItemSkinState? coating,string? atlas)
        {
            Sprite art;
            if(atlas!=null || coating!=null || specimen==BoxCutterTreatment.SpriteName || specimen==StationPair.Mate)
            {
                var source=RenderHandler.LoadFromAtlas(atlas??WeaponFinish.All.FirstOrDefault(entry=>entry.Name==specimen)?.Atlas??BoxCutterTreatment.Atlas,specimen);
                if(source==null)return;
                art=source;
                if(coating!=null)
                {
                    art=SpriteRenderer.Preview(null,source,coating,out string key,specimen);
                    if(key.Length!=0)retained.Add(key);
                }
            }
            else art=CustomUIManager.Instance.GetModSprite(ModEntry.Id,specimen);
            if(art!=null)b.AddImage(art,art.rect.width*2,art.rect.height*2,"specimen");
        }

        static partial void ArrangeBusiness(CustomUIBuilder b,int number)
        {
            var root=b.Handle.ContentRoot;
            var scroll=root.GetComponentInChildren<ScrollRect>(true);
            if(scroll==null)return;
            string stock;
            switch(number)
            {
                case 11:case 13:case 14:case 24:case 25:stock="tools";break;
                case 15:case 33:stock="shelf";break;
                case 19:stock="showcase";break;
                case 26:stock="jar";break;
                case 28:stock="fitting";break;
                case 29:case 31:stock="dispatch";break;
                default:stock="invoice";break;
            }
            bool bench=stock=="tools" || stock=="fitting" || stock=="showcase";
            var holder=scroll.transform;
            while(holder.parent!=null && holder.parent!=root)holder=holder.parent;
            holder.name="label_body";
            if(scroll.GetComponent<Image>() is Image background)background.color=Color.clear;
            var ink=bench?new Color32(227,231,219,255):new Color32(55,48,39,255);
            foreach(var t in scroll.GetComponentsInChildren<TMP_Text>(true))
            {t.fontSize=15;t.enableWordWrapping=true;t.color=t.GetComponentInParent<Button>()!=null?Color.white:ink;}
            foreach(var t in scroll.GetComponentsInChildren<Text>(true))
            {t.fontSize=15;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.color=t.GetComponentInParent<Button>()!=null?Color.white:ink;}
            foreach(var button in scroll.GetComponentsInChildren<Button>(true))
            {
                if(button.targetGraphic is Image img){img.sprite=null;img.color=Color.white;}
                var colors=button.colors;colors.normalColor=bench?new Color32(71,91,85,255):new Color32(68,97,88,255);
                colors.highlightedColor=Color.Lerp(colors.normalColor,Color.white,.19f);
                colors.selectedColor=colors.normalColor;colors.disabledColor=new Color32(118,116,105,255);
                button.colors=colors;

            }
            // Only the signed decision and navigation leave the scrolling detail area.
            foreach(var button in scroll.GetComponentsInChildren<Button>(true))
            {
                var node=button.transform;
                while(node!=null && node!=scroll.content)
                {
                    if(node.name=="button_sign" || node.name=="button_apply" || node.name=="button_accept" ||
                       node.name=="button_mix" || node.name=="button_print" || node.name=="button_strip" ||
                       node.name=="button_back" || node.name=="button_close" || node.name=="button_workshop_close")
                    {node.SetParent(root,false);break;}
                    node=node.parent;
                }
            }
            bool docket=stock=="invoice" || stock=="dispatch";
            int specimenHeight=stock=="dispatch"?64:docket?57:116;
            var slots=new List<FormSlot>{
                new FormSlot("identity",24,11,420,35,18),new FormSlot("date",457,12,103,32,15),
                new FormSlot("body",docket?25:206,docket?115:60,docket?535:354,docket?185:260,15),
                new FormSlot("specimen",docket?25:29,stock=="dispatch"?49:docket?52:92,docket?134:148,specimenHeight,0),
                new FormSlot("balance",docket?177:29,docket?54:219,docket?378:151,docket?53:92,16),
                new FormSlot("back",308,341,136,31,14),new FormSlot("close",450,341,112,31,14),
                new FormSlot("workshop_close",450,341,112,31,14)
            };
            foreach(string primary in new[]{"sign","apply","accept","mix","print","strip"})
                slots.Add(new FormSlot(primary,25,341,272,31,15));
            ShowForm(b,bench,layout:slots.ToArray(),texture:"trade_"+stock,pageWidth:584,pageHeight:386,show:false);
            if(number==29 && scroll.viewport!=null && scroll.content!=null)
            {
                // ContentSizeFitter lives on Content, below the paper's disabled root layout.
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
                var pos=scroll.content.anchoredPosition;
                var section=scroll.content.Find("label_line_section") as RectTransform;
                pos.y=WholesaleScrollPosition(wholesaleOffset,pos.y,fittingTop,section!=null?RowTop(scroll,section):(float?)null,
                    scroll.content.rect.height-scroll.viewport.rect.height);
                scroll.content.anchoredPosition=pos;
            }
            var figure=root.Find("image_specimen") as RectTransform;
            if(figure!=null && figure.GetComponent<Image>() is Image image && image.sprite!=null)
            {
                float w=image.sprite.rect.width,h=image.sprite.rect.height;
                int scale=Mathf.FloorToInt(Mathf.Min((docket?134:148)/w,specimenHeight/h));
                if(scale>0){var mid=(figure.anchorMin+figure.anchorMax)*.5f;figure.anchorMin=figure.anchorMax=mid;
                    figure.sizeDelta=new Vector2(w*scale,h*scale);figure.anchoredPosition=Vector2.zero;}
            }
        }

        private static void FitScrollControls(ScrollRect scroll,float bodyWidth)
        {
            var content=scroll.content;
            if(content==null)return;
            var list=content.GetComponent<VerticalLayoutGroup>();
            if(list!=null)
            {
                var pad=list.padding;
                list.padding=new RectOffset(Mathf.Max(6,pad.left),Mathf.Max(8,pad.right),
                    Mathf.Max(4,pad.top),Mathf.Max(4,pad.bottom));
                list.spacing=Mathf.Max(6,list.spacing);
            }
            // The viewport may reserve its native scrollbar even before first layout.
            float inner=bodyWidth-32-(list==null?14:list.padding.horizontal);
            foreach(var button in content.GetComponentsInChildren<Button>(true))
            {
                var row=(RectTransform)button.transform;
                while(row.parent!=content && !row.name.StartsWith("button",System.StringComparison.Ordinal)
                    && row.parent is RectTransform parent)row=parent;
                float available=inner;
                for(var node=row.parent;node!=null && node!=content;node=node.parent)
                {
                    var group=node.GetComponent<HorizontalLayoutGroup>();
                    if(group==null)continue;
                    int columns=Mathf.Max(1,node.childCount);
                    group.spacing=Mathf.Max(6,group.spacing);
                    available=(available-group.padding.horizontal-(columns-1)*group.spacing)/columns;
                }
                bool choice=row.name.StartsWith("button_choice_",System.StringComparison.Ordinal);
                float width=0,height=choice?52:28;
                float textWidth=Mathf.Max(15,available-14);
                foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    if(label.rectTransform!=row)Caption(label.rectTransform);
                    width=Mathf.Max(width,label.GetPreferredValues(label.text,Mathf.Infinity,Mathf.Infinity).x);
                    height=Mathf.Max(height,label.GetPreferredValues(label.text,textWidth,Mathf.Infinity).y+10);
                }
                foreach(var label in button.GetComponentsInChildren<Text>(true))
                {
                    if(label.rectTransform!=row)Caption(label.rectTransform);
                    var settings=label.GetGenerationSettings(new Vector2(textWidth,0));
                    width=Mathf.Max(width,label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text,settings)/label.pixelsPerUnit);
                    height=Mathf.Max(height,label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text,settings)/label.pixelsPerUnit+10);
                }
                var size=row.GetComponent<LayoutElement>() ?? row.gameObject.AddComponent<LayoutElement>();
                size.minWidth=size.preferredWidth=Mathf.Ceil(choice?available:Mathf.Min(available,Mathf.Max(40,width+16)));
                size.minHeight=size.preferredHeight=Mathf.Ceil(height);
                size.flexibleHeight=0;
                row.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.minWidth);
                row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.minHeight);
            }
        }
    }
}
