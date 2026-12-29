using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Dragon {
    readonly FramePlayer frames;
    long reactionSerial,turnSerial;

    // The UI state machine owns lifetimes. The player only sees a name and a trigger.
    static string ReactionName(int id) {
        switch(id) {
            case 2:return "tap_horn";
            case 4:return "tap_rapid";
            case 7:return "tap_curl";
            case 8:return "tap_hold";
            case 9:return "tap_ear";
            case 10:return "tap_right_cheek";
            case 11:return "tap_head";
            case 12:return "tap_hand";
            case 13:return "tap_left_cheek";
            case 14:return "tap_wake";
            case 15:return "tap_laptop";
            default:return "idle";
        }
    }
    string ActionName(int state,long now,out long trigger,out int pose) {
        // A poll can span an entire turn with no intervening render.
        trigger=turnSerial;pose=0;
        switch(state) {
            case 1:if(typingPreview)trigger=previewSerial;pose=1;return "work";
            case 2:pose=2;return Special&&aborted?"stopped":"low";
            case 3:pose=3;return "done";
            case 4:trigger=greetingAt;pose=4;return "happy";
            case 5:pose=5;return "night";
            case 7:pose=7;return "medal";
            case 10:return "thinking";
            case 11:trigger=entry;return "entry";
            case 12:pose=5;return "sleep";
            case 13:trigger=lifted;return "drag";
            case 14:
                if(reaction==null)return "idle";
                trigger=reactionSerial;
                int id=reaction.At(now-reactAt);
                pose=id==15?1:id==4?2:4;
                return ReactionName(id);
            case 15:trigger=landed;return "land";
            default:return "idle";
        }
    }
    void Scene(Graphics g,long ms){ DrawCharacter(g,ms,State(ms)); }
    bool waitingForPose;
#if SILVER_TEST
    internal Bitmap testPose;
#endif
    void DrawCharacter(Graphics g,long ms,int state) {
        int pose;long trigger;
        string action=ActionName(state,ms,out trigger,out pose);
        long at=state==14?reactAt:state==15?landed:state==11?entry:state==3?doneAt:-1;
#if SILVER_TEST
        testPose=null;
#endif
        waitingForPose=!frames.Paint(action,ms,trigger,at,frame=>DrawPose(g,frame,action,pose));
    }
    void DrawPose(Graphics g,Bitmap frame,string action,int pose){
#if SILVER_TEST
        testPose=frame;
#endif
        Rectangle source;
        if(frame!=null)source=new Rectangle(Point.Empty,frame.Size);
        else {
            int cell=frames.Pose(action,pose);
            frame=cell<4?sheet:bonus;
            // Read one entire native cell, using the same 2x2 layout as macOS.
            source=new Rectangle(cell%2*627,(cell%4)/2*627,627,627);
        }
        // Contain the full canvas above the separate status strip. No motion transform.
        float factor=164f*scale/Math.Max(source.Width,source.Height);
        float w=source.Width*factor,h=source.Height*factor;
        var dest=new RectangleF((180*scale-w)/2,168*scale-h,w,h);
        var saved=g.Save();
        try {
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(frame,dest,source,GraphicsUnit.Pixel);
        } finally { g.Restore(saved); }
    }
}
