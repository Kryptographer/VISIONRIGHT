using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        // Each ridge is a real one-minute trace. Missing buckets break the profile rather than bridging gaps.
        private static void RidgeSurvey(Scene sc,RectangleF frame)
        {
            Graphics g=sc.G; Skin s=sc.S; var save=g.Save();
            try
            {
                g.SetClip(frame,CombineMode.Intersect);
                using(var wash=new LinearGradientBrush(frame,Hex(0x101C19),Hex(0x263A2F),92)) g.FillRectangle(wash,frame);
                float drift=frame.Width*.21f, len=frame.Width-drift-61, left=frame.X+25, back=frame.Y+frame.Height*.42f;
                float depth=frame.Height*.47f, amp=frame.Height*.34f;
                for(int k=0;k<=12;k++)
                {
                    float x=left+len*k/12;
                    Line(g,Hex(0x435C4A),1,x+drift,back,x,back+depth);
                }
                float scan=Loop(sc.Phase,1,0), bx=left+drift+len*scan;
                for(int i=0;i<sc.Count;i++)
                {
                    Meter m=sc.M[i];float v=sc.Count==1?.55f:i/(float)(sc.Count-1);
                    float x0=left+drift*(1-v),y0=back+depth*v;
                    Line(g,Hex(0x597563),1,x0,y0,x0+len,y0);
                    float[] series=Buckets(m,60);Color c=Mix(s.Secondary,s.Ink,.12f+v*.63f);
                    using(var sticks=new Pen(Fade(c,100),1))
                    using(var profile=new Pen(c,sc.Tall?1.9f:2.2f))
                        for(int k=0;k<series.Length;k++)
                        {
                            if(series[k]<0)continue;
                            float xx=x0+len*k/59, yy=y0-amp*series[k];
                            g.DrawLine(sticks,xx,y0,xx,yy);
                            if(k>0 && series[k-1]>=0)g.DrawLine(profile,xx-len/59,y0-amp*series[k-1],xx,yy);
                            if(Math.Abs(k/59f-scan)<.017f)Dot(g,s.Primary,xx,yy,4);
                        }
                    FittedLabel(g,m.Tag,new RectangleF(x0+len+4,y0-12,31,23),14,c,"Consolas",FontStyle.Bold);
                }
                Line(g,Fade(s.Primary,172),1.6f,bx,back,bx-drift,back+depth);
                Dot(g,s.Primary,bx-drift,back+depth,3.5f);
                FittedLabel(g,"-60 S",new RectangleF(left,frame.Bottom-26,65,21),13,s.Label,"Consolas",FontStyle.Bold);
                FittedLabel(g,"NOW",new RectangleF(left+len-68,frame.Bottom-26,68,21),13,s.Ink,"Consolas",FontStyle.Bold,StringAlignment.Far);
            }
            finally{g.Restore(save);}
        }
        private static void RangeRidges(Scene sc)
        {
            Graphics g=sc.G; Skin s=sc.S; float w=sc.W,h=sc.H,head=sc.Tall?138:77,end=sc.Tall?650:340;
            Fill(g,new RectangleF(0,0,w,head),s.Panel);
            FittedLabel(g,"SURFACE SURVEY   /   SAMPLE HISTORY",new RectangleF(20,5,w-40,25),16,s.Secondary,"Consolas",FontStyle.Bold);
            FittedLabel(g,sc.Title,new RectangleF(15,27,w*.76f,head-30),53,s.Ink,Thin,FontStyle.Regular);
            FittedLabel(g,sc.Blocks,new RectangleF(w*.77f,26,w*.23f-20,head-31),20,s.Primary,Condensed,FontStyle.Bold,StringAlignment.Far);
            RidgeSurvey(sc,RectangleF.FromLTRB(10,head+6,w-10,end));
            var cells=Cells(RectangleF.FromLTRB(13,end+9,w-13,h-8),sc.Count,sc.Tall?2:Math.Min(sc.Count,6),6);
            for(int i=0;i<cells.Length;i++)
            {
                RectangleF r=cells[i];Meter m=sc.M[i];
                Line(g,s.Rule,1,r.X,r.Y,r.Right,r.Y);
                FittedLabel(g,m.Tag+"    "+m.Short,new RectangleF(r.X+3,r.Y+2,r.Width-6,r.Height*.25f),15,s.Secondary,"Consolas",FontStyle.Bold);
                FittedLabel(g,ReadingLabel(m),new RectangleF(r.X,r.Y+r.Height*.24f,r.Width,r.Height*.44f),37,s.Ink,Numeral,FontStyle.Regular);
                FittedLabel(g,"PEAK  "+(m.Runs.Count==0?"--":ScaleLabel(m,m.Peak)),new RectangleF(r.X+3,r.Y+r.Height*.69f,r.Width-6,r.Height*.29f),
                    14,s.Label,"Consolas",FontStyle.Regular);
            }
        }
    }
}
