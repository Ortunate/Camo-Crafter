using System;
using System.Collections.Generic;
using UnityEngine;

namespace CsSkin.Mod
{
    internal static partial class HandKit
    {
        private static readonly PaperSurface treatment=new PaperSurface("cs_skin.treatment",80);
        private static readonly PaperSurface pairAlbum=new PaperSurface("cs_skin.pair_album",120);
        private static readonly PaperSurface collectorQuote=new PaperSurface("cs_skin.collector_quote",40);
        private static readonly PaperSurface caseLabel=new PaperSurface("cs_skin.case_label",90);
        private static readonly PaperSurface appointments=new PaperSurface("cs_skin.appointments",-114);
        internal static bool StationeryRecordsOpen=>appointments.Handle?.IsVisible==true ||
            purchase.Handle?.IsVisible==true || BusinessWindow(35)?.IsVisible==true;
        private static readonly PaperSurface album=new PaperSurface("cs_skin.sample_album",92);
        private static readonly PaperSurface attendance=new PaperSurface("cs_skin.attendance",112);
        internal static CustomUIBuilder CrewSheet()=>purchase.Open("crew_title",550,418,passiveRefresh);
        internal static bool CurrentCrewSheet(CustomUIBuilder b)=>purchase.Builder==b && b.Handle.IsVisible && b.Handle.IsAlive;
        internal static void FinishCrewSheet(CustomUIBuilder b,bool signing)
        {
            FinishDesk(b,signing?"purchase_sign":"purchase");
            purchase.Observe(CrewDesk.Refresh,CrewRevision());
        }
        private static readonly PaperSurface purchase=new PaperSurface("cs_skin.crew_purchase",-54);
        internal static void FinishDesk(CustomUIBuilder b,string kind){StyleDesk(b,kind);if(!passiveRefresh)b.Show();}
        internal static void ScrollStock(CustomUIBuilder b)=>RevealStock(b);
        static partial void RevealStock(CustomUIBuilder b);
        static partial void DrawCaseLoad(CustomUIBuilder b,int tins,int capacity);
        static partial void StyleDesk(CustomUIBuilder b,string kind);
        private static readonly PaperSurface workshopBench=new PaperSurface("cs_skin.workshop_bench",-60);
        private static readonly PaperSurface folder=new PaperSurface("cs_skin.order_folder",-184);
        private static readonly PaperSurface tray=new PaperSurface("cs_skin.coating_tray",213);
        private static readonly PaperSurface diagnostics=new PaperSurface("cs_skin.workshop_settings",0);
        private static bool passiveRefresh;
        static partial void RebuildDeskContent(CustomUIWindow owner,ref CustomUIBuilder builder,bool keepTrack);

        private sealed class PaperSurface
        {
            private readonly string id;
            private readonly int offset;
            internal CustomUIWindow? Handle;
            internal readonly List<string> Pins=new List<string>();
            private int day;
            private string record="";
            private string? crewBooking;
            private StoreClient? visitor;
            private Action? hideMessageUnderlay;
            private string[] gated=Array.Empty<string>();
            private bool departed;
            internal CustomUIBuilder? Builder;
            internal Action? Refresh;
            internal Action<bool>? CheckShelf;
            internal bool WatchesShelf=>CheckShelf!=null && Handle?.IsAlive==true && Handle.IsVisible;
            internal bool Current(CustomUIBuilder page)=>Builder==page && Handle==page.Handle &&
                page.Handle.IsAlive && page.Handle.IsVisible;
            internal int Seen;
            internal Func<int>? Revision;
            private float scrollOffset=-1;

            internal PaperSurface(string id,int offset){this.id=id;this.offset=offset;}
            internal CustomUIBuilder Open(string title,int width,int height,bool reuse=false)
            {
                CheckShelf=null;
                scrollOffset=-1;
                if(reuse && Builder!=null && Handle!=null && Handle.IsAlive && Handle.IsVisible)
                {
                    if(this==folder)crewBooking=CrewDesk.Booking?.Proof;
                    bool keepTrack=id=="cs_skin.business_29";
                    if(!keepTrack)ReadEnamelOffset(Handle,ref scrollOffset);
                    foreach(string key in Pins)SpriteRenderer.Unpin(key);
                    Pins.Clear();
                    var next=Builder;
                    RebuildDeskContent(Handle,ref next,keepTrack);
                    return Builder=next;
                }
                var position=Handle!=null && Handle.IsAlive?Handle.Rect.anchoredPosition:new Vector2(offset,0);
                // CreateWindow retires the old page with this ID before registering its replacement.
                var page=CustomUIManager.Window(id,L(title),CustomUIManager.LAYER_PAPER)
                    .SetSize(width,height).SetPosition(position).SetDraggable(true).SetCloseOnEscape();
                var owner=page.Handle;
                Handle=owner;day=tickets.Day;record=tickets.Record;visitor=null;departed=false;hideMessageUnderlay=null;
                if(this==folder)crewBooking=CrewDesk.Booking?.Proof;
                page.OnClose(()=>{
                    if(!ReferenceEquals(owner,Handle))return;
                    Handle=null;visitor=null;Builder=null;Refresh=null;Revision=null;CheckShelf=null;
                    foreach(string key in Pins)SpriteRenderer.Unpin(key);
                    Pins.Clear();
                });
                return Builder=page;
            }
            internal void Observe(Action redraw,int? revision=null,Func<int>? readRevision=null)
            {
                Refresh=redraw;Revision=readRevision;Seen=revision??DeskRevision();
                if(scrollOffset>=0 && Handle!=null)RestoreEnamelOffset(Handle,scrollOffset);
            }
            internal void UpdateIfChanged(int revision)
            {
                if(Handle?.IsAlive!=true || !Handle.IsVisible || Seen==revision || Refresh==null)return;
                Seen=revision;
                Refresh();
            }
            internal bool FocusCurrent()
            {
                CheckVisitor();
                if(Handle==null || !Handle.IsAlive || departed || day!=tickets.Day || record!=tickets.Record ||
                    this==folder && crewBooking!=CrewDesk.Booking?.Proof)return false;
                Handle.Show();
                return true;
            }
            internal void RequireVisitor(CustomUIBuilder page,StoreClient? client,string? covered=null,params string[] controls)
            {
                visitor=client;gated=controls;
                if(covered!=null)
                {
                    var underlay=page.Handle.Get(covered);
                    hideMessageUnderlay=()=>underlay?.SetVisible(false);
                    if(client==null)hideMessageUnderlay();
                }
                page.AddLabel(L("slip_left"),"visit_status");
                page.Last.SetVisible(client==null);
            }
            internal void CheckVisitor()
            {
                if(visitor==null || Handle==null || Here(visitor))return;
                visitor=null;departed=true;hideMessageUnderlay?.Invoke();
                foreach(string key in gated)Handle.Get(key)?.SetInteractable(false);
                Handle.Get("visit_status")?.SetVisible(true);
            }
            internal void Close(){if(Handle!=null && Handle.IsAlive)Handle.Close();}
        }
        internal static void CheckPaperVisitors(){folder.CheckVisitor();tray.CheckVisitor();RefreshTrayStock();RefreshCrewIndex();}
        internal static void ClosePapers(){CloseGuide();folder.Close();tray.Close();diagnostics.Close();workshopBench.Close();appointments.Close();album.Close();attendance.Close();purchase.Close();treatment.Close();collectorQuote.Close();pairAlbum.Close();caseLabel.Close();foreach(var page in businessPages.Values)page.Close();}
        internal static void ReadPhysicalFolder(){if(!folder.FocusCurrent())OpenFiledBook();}
    }
}
