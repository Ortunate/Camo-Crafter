using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static readonly FormSlot[] ProofLayout={
            new FormSlot("piece",21,10,287,30,19),
            new FormSlot("color",327,11,151,29,16),
            new FormSlot("before",24,63,207,23,15),
            new FormSlot("after",269,63,207,23,15),
            new FormSlot("original",30,100,192,48,0),
            new FormSlot("finished",274,100,192,48,0),
            new FormSlot("mask",251,171,224,29,14),
            new FormSlot("reserve",56,172,190,28,15),
            new FormSlot("status",22,210,448,39,15),
            new FormSlot("apply",21,254,292,32,16),
            new FormSlot("cancel",329,254,146,32,15)
        };
        private static readonly FormSlot[] PairLayout={
            new FormSlot("heading",28,11,337,30,19),
            new FormSlot("day",373,11,145,30,16),
            new FormSlot("cutter",29,53,230,29,15),
            new FormSlot("knife",279,53,232,29,15),
            new FormSlot("left",80,97,128,32,0),
            new FormSlot("right",317,97,160,32,0),
            new FormSlot("body",28,151,486,159,15),
            new FormSlot("settle",29,319,483,34,16),
            new FormSlot("sign",28,362,329,32,15),
            new FormSlot("back",371,362,144,32,15)
        };
        private static readonly FormSlot[] CaseLayout={
            new FormSlot("seal",28,16,156,33,20),
            new FormSlot("grade",199,13,275,40,17),
            new FormSlot("specimen",23,66,96,64,0),
            new FormSlot("load",126,72,150,35,18),
            new FormSlot("listing",283,69,192,38,17),
            new FormSlot("floor",126,112,343,30,16),
            new FormSlot("body",27,162,445,164,15),
            new FormSlot("back",26,342,272,32,15),
            new FormSlot("close",313,342,160,32,15)
        };
        private static readonly FormSlot[] AgendaLayout={
            new FormSlot("day",32,10,170,26,15),new FormSlot("heading",219,9,244,28,19),
            new FormSlot("tab0",30,46,140,30,15),new FormSlot("tab1",177,46,140,30,15),new FormSlot("tab2",324,46,140,30,15),
            new FormSlot("body",32,90,431,211,15),new FormSlot("back",296,313,167,29,15)
        };
        private static readonly FormSlot[] AlbumLayout={
            new FormSlot("day",27,14,242,26,16),new FormSlot("signed",304,14,165,26,15),new FormSlot("hero",33,78,242,120,0),
            new FormSlot("empty",49,80,209,110,17),new FormSlot("finish",305,76,163,32,19),
            new FormSlot("method",305,110,161,44,15),new FormSlot("wear",305,158,166,40,14),
            new FormSlot("customer",305,201,164,40,15),new FormSlot("signlink",304,248,165,27,14),
            new FormSlot("pinterms",29,213,249,52,13),new FormSlot("pin",34,270,235,26,13),
            new FormSlot("prev",30,305,132,29,14),new FormSlot("pair",174,305,141,29,14),new FormSlot("next",328,305,140,29,14)
        };
        private static readonly FormSlot[] AttendanceLayout={
            new FormSlot("day",26,11,290,24,17),new FormSlot("sign_state",345,11,116,24,14),
            new FormSlot("goods",26,57,264,55,16),new FormSlot("forecast",311,54,150,59,18),
            new FormSlot("seats",26,127,432,33,15),new FormSlot("actual",26,170,432,32,17),
            new FormSlot("wallet",26,205,432,36,14),new FormSlot("supplier",26,246,432,42,14),
            new FormSlot("back",300,298,160,26,14)
        };
        private static readonly FormSlot[] PurchaseLayout={
            new FormSlot("heading",31,11,330,35,20),new FormSlot("day",392,12,116,28,14),
            new FormSlot("quantity",30,59,199,36,16),new FormSlot("balance",249,59,259,36,16),
            new FormSlot("body",33,111,473,191,15),new FormSlot("pick",30,323,200,29,14),new FormSlot("back",270,323,238,29,14)
        };
        private static readonly FormSlot[] CrewSignLayout=PurchaseLayout.Where(s=>s.Id!="body").Concat(new[]{
            new FormSlot("now",32,105,230,63,15),new FormSlot("later",274,105,230,63,15),
            new FormSlot("body",33,175,473,127,15)
        }).ToArray();
        private static readonly FormSlot[] PairAlbumLayout={
            new FormSlot("day",27,14,242,26,16),new FormSlot("signed",304,14,165,26,15),
            new FormSlot("left_label",27,61,235,36,15),new FormSlot("right_label",303,61,167,36,14),
            new FormSlot("left",83,123,128,32,0),new FormSlot("right",303,123,160,32,0),
            new FormSlot("settled",303,174,168,86,15),new FormSlot("pinterms",29,213,249,52,13),
            new FormSlot("pin",34,270,235,26,13),new FormSlot("prev",30,305,132,29,14),
            new FormSlot("pair",174,305,141,29,14),new FormSlot("next",328,305,140,29,14)
        };
        static partial void RevealStock(CustomUIBuilder b)
        {
            var scroll=b.Handle.ContentRoot.GetComponentInChildren<ScrollRect>(true);
            if(scroll==null || scroll.content==null || scroll.viewport==null)return;
            var row=b.Handle.Get("stock_section");
            if(row==null)return;

            var top=scroll.content.InverseTransformPoint(row.Rect.TransformPoint(new Vector3(0,row.Rect.rect.yMax,0)));
            float range=scroll.content.rect.height-scroll.viewport.rect.height;
            if(range>0)scroll.verticalNormalizedPosition=1-Mathf.Clamp01((scroll.content.rect.yMax-top.y)/range);
        }
        static partial void DrawCaseLoad(CustomUIBuilder b,int tins,int capacity)
        {
            for(int i=0;i<capacity;i++)
                Mark(b.Handle.ContentRoot,128+i*12,103,9,5,502,386,
                    i<tins?new Color32(61,115,102,255):new Color32(177,174,148,255));
        }
        static partial void StyleDesk(CustomUIBuilder b,string kind)
        {
            var root=b.Handle.ContentRoot;
            var scroll=root.GetComponentInChildren<ScrollRect>(true);
            if(scroll!=null)
            {
                var holder=scroll.transform;
                while(holder.parent!=null && holder.parent!=root)holder=holder.parent;
                if(holder.parent==root)holder.name="label_body";
                foreach(var text in scroll.GetComponentsInChildren<TMP_Text>(true))
                {
                    bool action=text.GetComponentInParent<Button>()!=null;
                    text.color=action?new Color32(255,250,235,255):new Color32(55,48,39,255);
                    text.fontSize=15;text.enableWordWrapping=true;
                }
                foreach(var text in scroll.GetComponentsInChildren<Text>(true))
                {
                    text.color=text.GetComponentInParent<Button>()!=null?Color.white:new Color32(55,48,39,255);
                    text.fontSize=15;text.horizontalOverflow=HorizontalWrapMode.Wrap;
                }
                foreach(var button in scroll.GetComponentsInChildren<Button>(true))
                {
                    if(button.targetGraphic is Image face){face.sprite=null;face.color=Color.white;}
                    var colors=button.colors;colors.normalColor=new Color32(67,94,86,255);
                    colors.highlightedColor=new Color32(84,115,104,255);colors.selectedColor=colors.normalColor;
                    button.colors=colors;

                }
                if(scroll.GetComponent<Image>() is Image bg)bg.color=new Color32(255,255,255,0);
            }
            FormSlot[] slots;
            int w,h;
            string texture="desk_"+kind;
            switch(kind)
            {
                case "proof":slots=ProofLayout;w=500;h=300;break;
                case "pair":slots=PairLayout;w=544;h=410;break;
                case "case":slots=CaseLayout;w=502;h=386;break;
                case "agenda":slots=AgendaLayout;w=494;h=350;break;
                case "album":slots=AlbumLayout;w=498;h=346;break;
                case "pairalbum":slots=PairAlbumLayout;w=498;h=346;texture="desk_album";break;
                case "attendance":slots=AttendanceLayout;w=488;h=332;break;
                case "stock":slots=StockPaperLayout;w=468;h=289;texture="counter_work_paper";break;
                case "settings":slots=SettingsPaperLayout;w=408;h=189;texture="counter_work_paper";break;
                case "purchase_sign":slots=CrewSignLayout;texture="desk_purchase";w=538;h=366;break;
                default:slots=PurchaseLayout;w=538;h=366;break;
            }
            ShowForm(b,kind=="proof",layout:slots,texture:texture,pageWidth:w,pageHeight:h,show:false);
        }
    }
}


