using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void ChartStock(Scene sc,RectangleF paper)
        {
            Graphics g=sc.G;Skin s=sc.S;
            Fill(g,paper,s.Panel);
            var save=g.Save();
            try
            {
                g.SetClip(paper,CombineMode.Intersect);
                float feed=18*Loop(sc.Phase,1,0);
                for(float x=paper.X-18+feed;x<paper.Right;x+=18)Line(g,Fade(s.Rule,80),1,x,paper.Y,x,paper.Bottom);
                for(float y=paper.Y+11;y<paper.Bottom;y+=18)Line(g,Fade(s.Rule,65),1,paper.X,y,paper.Right,y);
                using(var hole=new SolidBrush(s.Background))
                    for(float x=paper.X-28+Loop(sc.Phase,1,0)*28;x<paper.Right;x+=28)
                    {
                        g.FillEllipse(hole,x,paper.Y+3,5,5);g.FillEllipse(hole,x,paper.Bottom-8,5,5);
                    }
            }
            finally{g.Restore(save);}
            Line(g,s.Rule,1,paper.X,paper.Y+11,paper.Right,paper.Y+11);
            Line(g,s.Rule,1,paper.X,paper.Bottom-11,paper.Right,paper.Bottom-11);
        }
        private static void StripRecorder(Scene sc)
        {
            Graphics g=sc.G;Skin s=sc.S;float w=sc.W,h=sc.H,spine=sc.Tall?0:249,head=sc.Tall?154:0;
            var band=sc.Tall?new RectangleF(0,0,w,head):new RectangleF(0,0,spine,h);
            Fill(g,band,s.Background);
            FittedLabel(g,"REC    /    INSTRUMENT 04",new RectangleF(16,12,band.Width-32,26),15,s.Primary,"Consolas",FontStyle.Bold);
            FittedLabel(g,sc.Title,new RectangleF(12,45,band.Width-24,sc.Tall?55:82),49,Color.White,Condensed,FontStyle.Bold|FontStyle.Italic);
            if(!sc.Tall)
            {
                float cx=spine*.49f,cy=h*.48f,outer=spine*.32f;
                Dot(g,Hex(0x706E61),cx,cy,outer);Dot(g,s.Panel,cx,cy,outer-6);
                using(var line=new Pen(Hex(0xB4AD97),1))
                    for(float rad=outer*.43f;rad<outer-7;rad+=4)g.DrawEllipse(line,cx-rad,cy-rad,rad*2,rad*2);
                for(int j=0;j<3;j++)
                {
                    PointF pt=Polar(cx,cy,outer*.23f,j*120+sc.Phase*360);
                    Dot(g,s.Background,pt.X,pt.Y,outer*.075f);
                }
                Dot(g,s.Primary,cx,cy,5);
                FittedLabel(g,"PAPER FEED   /   60 S",new RectangleF(16,h*.72f,spine-32,38),17,s.Label,"Consolas",FontStyle.Bold);
                Line(g,s.Rule,1,16,h*.72f+40,spine-16,h*.72f+40);
            }
            FittedLabel(g,sc.Clock,new RectangleF(15,band.Bottom-54,band.Width-30,44),32,s.Panel,"Consolas",FontStyle.Bold);
            var paper=RectangleF.FromLTRB(spine+8,head+7,w-9,h-7);ChartStock(sc,paper);
            float pad=sc.Tall?9:15,inner=paper.Width-2*pad,x=paper.X+pad;
            float titleY=paper.Y+14;
            FittedLabel(g,"CONTINUOUS RECORD",new RectangleF(x,titleY,inner*.64f,31),24,s.Ink,"Georgia",FontStyle.Bold|FontStyle.Italic);
            FittedLabel(g,sc.Blocks,new RectangleF(x+inner*.65f,titleY,inner*.35f,31),16,s.Secondary,"Consolas",FontStyle.Bold,StringAlignment.Far);
            var lanes=Cells(RectangleF.FromLTRB(x,titleY+40,paper.Right-pad,paper.Bottom-29),sc.Count,1,2);
            for(int i=0;i<lanes.Length;i++)
            {
                RectangleF r=lanes[i];Meter m=sc.M[i];
                float split=sc.Tall?.26f:.22f;
                float x1=r.X+r.Width*split,x2=r.X+r.Width*(sc.Tall?.62f:.72f),cy=r.Y+r.Height/2;
                Line(g,Fade(s.Rule,160),1,r.X,r.Bottom,r.Right,r.Bottom);
                FittedLabel(g,m.Tag+" "+m.Short,new RectangleF(r.X,r.Y,r.Width*split-5,r.Height),26,s.Ink,Condensed,FontStyle.Bold);
                var chart=RectangleF.FromLTRB(x1,r.Y+r.Height*.13f,x2,r.Bottom-r.Height*.13f);PointF tip;
                Color ink=m.High?Hex(0xA9371F):i%2==0?s.Secondary:s.Ink;
                if(Spark(g,m,chart,ink,3,Fade(ink,24),out tip) && m.Ready)
                {
                    Line(g,ink,2,tip.X,tip.Y,x2+11,cy);
                    Dot(g,s.Primary,tip.X,tip.Y,4);
                    Shape(g,ink,new PointF(x2+6,cy-5),new PointF(x2+14,cy),new PointF(x2+6,cy+5));
                }
                Line(g,Fade(s.Primary,85),1,x2+8,r.Y,x2+8,r.Bottom);
                Readout(g,m,RectangleF.FromLTRB(x2+18,r.Y+4,r.Right,r.Bottom-4),sc.Tall?37:44,ink,ink,
                    "Georgia",StringAlignment.Far);
            }
            string source=Array.Exists(sc.Codes,IsLive)?"SENSOR + LIVE TRACES":sc.Live?"STAMPED LOCAL TIME   /   ONE MINUTE PER TRACE":"NO SENSOR FEED";
            FittedLabel(g,source,new RectangleF(x,paper.Bottom-28,inner,18),14,s.Secondary,"Consolas",FontStyle.Bold);
        }
    }
}
