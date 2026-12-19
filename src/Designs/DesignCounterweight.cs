using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void WeightBlock(Graphics g,RectangleF r,Color metal,Color shadow,bool active)
        {
            Fill(g,new RectangleF(r.X+7,r.Y+6,r.Width,r.Height),shadow);
            Fill(g,r,metal);
            Shape(g,Mix(metal,Color.White,.29f),new PointF(r.X,r.Y),new PointF(r.X+6,r.Y-5),new PointF(r.Right+6,r.Y-5),new PointF(r.Right,r.Y));
            Shape(g,Mix(metal,Color.Black,.30f),new PointF(r.Right,r.Y),new PointF(r.Right+6,r.Y-5),new PointF(r.Right+6,r.Bottom-5),new PointF(r.Right,r.Bottom));
            for(int i=1;i<4;i++) Line(g,shadow,2,r.X+2,r.Y+i*r.Height/4,r.Right-2,r.Y+i*r.Height/4);
            if(active)Fill(g,new RectangleF(r.X+5,r.Y+3,4,r.Height-6),Hex(0xFDCE7B));
        }
        private static void LoadRig(Scene sc,RectangleF area)
        {
            Graphics g=sc.G;Skin s=sc.S; Meter m=sc.M[0];
            float scale=Math.Min(area.Width/344,area.Height/304);
            var state=g.Save();
            try
            {
                g.TranslateTransform(area.X+(area.Width-344*scale)/2,area.Y+(area.Height-304*scale)/2);
                g.ScaleTransform(scale,scale);
                Fill(g,new RectangleF(65,49,185,232),Hex(0x312A28));
                for(int i=0;i<20;i++)Line(g,Hex(0x4F4139),1,66,56+i*11,249,56+i*11);
                for(int i=0;i<2;i++)
                {
                    float x=82+i*147;
                    Fill(g,new RectangleF(x,56,9,221),Hex(0xA69F91)); Fill(g,new RectangleF(x+5,56,3,221),Hex(0xDDD9C6));
                }
                float high=98,low=246,leftY=m.Ready?low-(low-high)*m.Level:(low+high)/2,rightY=low+high-leftY;
                float cx=157,cy=54,rad=57;
                using(var cable=new Pen(s.Label,3))
                {
                    g.DrawArc(cable,cx-rad,cy-43,rad*2,86,180,180);
                    g.DrawLine(cable,cx-rad,cy,cx-rad,leftY);g.DrawLine(cable,cx+rad,cy,cx+rad,rightY);
                }
                using(var bearing=new SolidBrush(Hex(0x706158)))g.FillEllipse(bearing,cx-rad+3,cy-40,rad*2-6,80);
                using(var ring=new Pen(s.Ink,2))g.DrawEllipse(ring,cx-rad+11,cy-33,rad*2-22,66);
                for(int i=0;i<6;i++)
                {
                    double a=Math.PI*2*(i/6f+(m.Ready?m.Level*.55f:0));
                    Line(g,Hex(0x362D2B),5,cx+(float)Math.Cos(a)*13,cy+(float)Math.Sin(a)*10,
                        cx+(float)Math.Cos(a)*40,cy+(float)Math.Sin(a)*28);
                }
                Dot(g,Hex(0x2A2523),cx,cy,12);Dot(g,Hex(0xDDD9C6),cx,cy,6);
                WeightBlock(g,new RectangleF(70,leftY,63,29),m.Ready?s.Primary:s.Rule,s.Background,m.Ready);
                WeightBlock(g,new RectangleF(184,rightY,60,27),s.Label,s.Background,false);
                for(int j=0;j<=10;j++)
                {
                    float yy=low-(low-high)*j/10;
                    Line(g,s.Label,1,266,yy,266+(j%5==0?14:7),yy);
                }
                FittedLabel(g,"MAX",new RectangleF(286,high-10,46,22),13,s.Label,"Consolas",FontStyle.Bold);
                FittedLabel(g,"MIN",new RectangleF(286,low-10,46,22),13,s.Label,"Consolas",FontStyle.Bold);
                if(m.Runs.Count!=0)
                {
                    float peak=low-(low-high)*m.Peak;
                    Shape(g,s.Primary,new PointF(263,peak),new PointF(256,peak-4),new PointF(256,peak+4));
                }
                if(m.Ready)
                {
                    Line(g,s.Secondary,2,245,leftY,280,leftY);
                    Dot(g,s.Primary,266,leftY,4);
                }
                Fill(g,new RectangleF(51,282,212,7),s.Rule);
                if(!m.Ready)
                {
                    Fill(g,new RectangleF(115,152,85,23),s.Background);
                    Center(g,"PARKED",new RectangleF(115,152,85,23),15,s.Label,"Consolas",FontStyle.Bold);
                }
                float lamp=Pulse(sc.Phase,1,0);
                Dot(g,Fade(s.Primary,(int)(28+lamp*48)),43,51,9);
                Dot(g,sc.Live?s.Primary:s.Rule,43,51,4);
            }
            finally{g.Restore(state);}
        }
        private static void Counterweight(Scene sc)
        {
            Graphics g=sc.G; Skin s=sc.S; float w=sc.W,h=sc.H,head=sc.Tall?114:78,baseY=sc.Tall?679:298;
            FittedLabel(g,"LIFT CELL  /  CALIBRATION SHEET",new RectangleF(19,5,w-38,25),15,s.Primary,"Consolas",FontStyle.Bold);
            FittedLabel(g,sc.Title,new RectangleF(15,27,w*.78f,head-28),54,s.Ink,Condensed,FontStyle.Bold);
            FittedLabel(g,sc.Clock,new RectangleF(w*.78f,24,w*.22f-16,head-28),20,s.Label,"Consolas",FontStyle.Bold,StringAlignment.Far);
            float artW=sc.Tall?w:w*.44f;
            var art=RectangleF.FromLTRB(8,head+4,artW-8,sc.Tall?baseY-198:h-11);
            Fill(g,art,s.Panel);LoadRig(sc,art);
            float x=sc.Tall?8:artW+6,y=sc.Tall?art.Bottom+6:head+4,span=w-x-8;
            RectangleF hero=RectangleF.FromLTRB(x,y,w-8,baseY);
            Fill(g,hero,s.Primary);
            Meter lead=sc.M[0];
            FittedLabel(g,"01  /  "+lead.Name.ToUpperInvariant(),new RectangleF(x+14,y+7,span-28,hero.Height*.19f),20,s.Background,"Consolas",FontStyle.Bold);
            Readout(g,lead,new RectangleF(x+13,y+hero.Height*.25f,span*.55f,hero.Height*.5f),113,s.Background,s.Background,Condensed,
                StringAlignment.Near,FontStyle.Bold|FontStyle.Italic);
            var history=new RectangleF(x+span*.61f,y+hero.Height*.24f,span*.35f,hero.Height*.41f);
            PointF headPoint;
            Spark(g,lead,history,s.Background,2.5f,Fade(s.Background,27),out headPoint);
            Line(g,Fade(s.Background,110),1,history.X,history.Bottom,history.Right,history.Bottom);
            string note=MeterNote(sc,0);
            if(lead.Ready && !IsLive(sc.Codes[0])) note+="   /   FULL SCALE  "+lead.Scale;
            FittedLabel(g,note,new RectangleF(x+14,hero.Bottom-hero.Height*.22f,span-28,hero.Height*.19f),19,s.Background,"Consolas",FontStyle.Bold);
            if(sc.Count==1)
            {
                RectangleF plot=RectangleF.FromLTRB(x+12,baseY+24,w-21,h-22);PointF end;
                Spark(g,lead,plot,s.Primary,3,Fade(s.Primary,25),out end);
                Line(g,s.Rule,1,plot.X,plot.Bottom,plot.Right,plot.Bottom);return;
            }
            var cells=Cells(RectangleF.FromLTRB(x,baseY+8,w-8,h-12),sc.Count-1,sc.Tall?2:(sc.Count>7?4:3),6);
            for(int i=0;i<cells.Length;i++)
            {
                Meter m=sc.M[i+1];RectangleF r=cells[i];
                Fill(g,r,s.Panel);
                FittedLabel(g,m.Tag+"  "+m.Short,new RectangleF(r.X+6,r.Y+1,r.Width-12,r.Height*.32f),19,s.Label,"Consolas",FontStyle.Bold);
                Readout(g,m,new RectangleF(r.X+8,r.Y+r.Height*.32f,r.Width-16,r.Height*.51f),58,s.Ink,s.Secondary,Numeral);
                Fill(g,new RectangleF(r.X+7,r.Bottom-8,r.Width-14,5),s.Rule);
                if(m.Ready)
                {
                    Fill(g,new RectangleF(r.X+7,r.Bottom-8,(r.Width-14)*m.Level,5),s.Primary);
                    Fill(g,new RectangleF(r.X+5+(r.Width-14)*m.Peak,r.Bottom-11,4,10),s.Ink);
                }
            }
        }
    }
}
