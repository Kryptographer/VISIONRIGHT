using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void GaitModel(Scene sc, RectangleF r)
        {
            Graphics g = sc.G; Skin s = sc.S;
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                Fill(g, r, s.Background);
                float scale = Math.Min(r.Width / 5.2f, r.Height / 2.85f);
                var v = new ExhibitView(r.X + r.Width * .51f, r.Y + r.Height * .66f, scale, .61, .38f);
                for (int k = -9; k <= 9; k++)
                {
                    PointF a = v.P(k,0,-12).P, b = v.P(k,0,12).P, c = v.P(-12,0,k).P, d = v.P(12,0,k).P;
                    Line(g, s.Rule, 1, a.X,a.Y,b.X,b.Y); Line(g,s.Rule,1,c.X,c.Y,d.X,d.Y);
                }
                float z0 = sc.M[0].Ready ? .54f + .52f * sc.M[0].Level : .54f;
                float cx = r.X + r.Width * .51f, cy = r.Y + r.Height * .66f;
                using (var shade = new SolidBrush(Hex(0x040505,150)))
                    g.FillEllipse(shade,cx-scale*1.38f,cy-scale*.30f,scale*2.76f,scale*.70f);
                for (int leg = 0; leg < 6; leg++)
                {
                    double angle = (leg * 60 + 22) * Math.PI / 180;
                    float dx = (float)Math.Cos(angle), dz = (float)Math.Sin(angle);
                    float gait = Loop(sc.Phase,2,leg % 2 * .5f);
                    float lift = Math.Max(0,(float)Math.Sin(gait*2*Math.PI))*.28f;
                    float reach = .19f * (float)Math.Cos(gait*2*Math.PI);
                    ExhibitPoint a = v.P(dx * .63f, z0, dz * .63f);
                    ExhibitPoint b = v.P(dx * 1.15f + reach * .4f, z0 + .28f, dz * 1.15f);
                    ExhibitPoint c = v.P(dx * 1.59f + reach, .35f + lift, dz * 1.59f);
                    ExhibitPoint foot = v.P(dx * 1.86f + reach, lift + .07f, dz * 1.86f);
                    v.Edge(Hex(0x1B2024),.18f,a,b); v.Edge(Hex(0x969D9D),.10f,a,b);
                    v.Edge(Hex(0x41494D),.17f,b,c); v.Edge(Hex(0xC8C7B9),.056f,b,c);
                    v.Edge(Hex(0x515C60),.08f,c,foot);
                    v.Box(dx*1.86f+reach,lift,dz*1.86f,.29f,.07f,.22f,s.Primary,Hex(0x713C17),s.Panel);
                    v.Box(dx*1.15f+reach*.4f,z0+.20f,dz*1.15f,.21f,.15f,.22f,s.Ink,s.Rule,s.Secondary);
                }
                const int sides = 8;
                for (int j = 0; j < sides; j++)
                {
                    double a = j*Math.PI*2/sides, b = (j+1)*Math.PI*2/sides;
                    float ax=(float)Math.Cos(a), az=(float)Math.Sin(a), bx=(float)Math.Cos(b), bz=(float)Math.Sin(b);
                    v.Quad(Mix(Hex(0x373D3F), Hex(0xA9AFA8), (1+ax)*.43f),
                        v.P(ax*.82f,z0,az*.82f),v.P(bx*.82f,z0,bz*.82f),v.P(bx*.77f,z0+.25f,bz*.77f),v.P(ax*.77f,z0+.25f,az*.77f));
                    v.Tri(Mix(Hex(0xAAB0AA),s.Ink,j*.055f),v.P(0,z0+.33f,0),v.P(ax*.77f,z0+.25f,az*.77f),v.P(bx*.77f,z0+.25f,bz*.77f));
                }
                v.Box(0,z0+.3f,0,.49f,.12f,.46f,s.Primary,s.Panel,Hex(0x9E501C));
                for(int port=0;port<5;port++)
                {
                    float vx=-.24f+.115f*port;
                    v.Edge(Hex(0x303738),.032f,v.P(vx,z0+.295f,-.58f),v.P(vx+.11f,z0+.315f,-.34f));
                }
                v.Paint(g);
                PointF hub=v.P(0,z0+.42f,0).P;
                float callX=hub.X-Math.Min(92,r.Width*.17f),callY=hub.Y-24;
                Line(g,s.Primary,1,hub.X,hub.Y-3,hub.X-16,callY);
                Line(g,s.Primary,1,hub.X-16,callY,callX,callY);
                Fill(g,new RectangleF(callX-34,callY-10,34,19),s.Primary);
                Center(g,"Z01",new RectangleF(callX-34,callY-10,34,19),12,s.Background,"Consolas",FontStyle.Bold);
                // A vertical fiducial measures the same normalized stroke that positions the deck.
                float x = r.Right-29, hi = r.Y+r.Height*.22f, lo = r.Bottom-r.Height*.17f;
                Line(g,s.Secondary,1,x,hi,x,lo);
                for(int j=0;j<=10;j++){float y=hi+(lo-hi)*j/10; Line(g,s.Label,1,x-(j%5==0?11:5),y,x,y);}
                if(sc.M[0].Ready)
                {
                    float mark=lo-(lo-hi)*sc.M[0].Level;
                    Line(g,s.Primary,4,x,mark,x,lo);
                    Shape(g,s.Primary,new PointF(x-13,mark),new PointF(x-26,mark-7),new PointF(x-26,mark+7));
                    float peak = lo-(lo-hi)*sc.M[0].Peak;
                    Line(g,s.Ink,3,x-8,peak,x+7,peak);
                }
            }
            finally { g.Restore(state); }
        }

        private static void GaitBench(Scene sc)
        {
            Graphics g=sc.G; Skin s=sc.S; float w=sc.W,h=sc.H,left=sc.Tall?w:w*.59f, deck=sc.Tall?600:h;
            FittedLabel(g,"ACTUATION   /   FIELD UNIT 06",new RectangleF(21,8,left-44,23),15,s.Primary,"Consolas",FontStyle.Bold);
            FittedLabel(g,sc.Title,new RectangleF(17,34,left-38,58),54,s.Ink,Condensed,FontStyle.Bold|FontStyle.Italic);
            GaitModel(sc,RectangleF.FromLTRB(8,99,left-9,deck-65));
            Fill(g,new RectangleF(9,deck-56,left-18,42),s.Primary);
            FittedLabel(g,"DECK STROKE  /  "+sc.M[0].Short,new RectangleF(18,deck-56,left*.61f,42),20,s.Background,Condensed,FontStyle.Bold);
            Readout(g,sc.M[0],new RectangleF(left*.63f,deck-53,left*.37f-21,36),39,s.Background,s.Background,Numeral,StringAlignment.Far);
            float x=sc.Tall?16:left+13,y=sc.Tall?deck+12:12,width=w-x-16;
            FittedLabel(g,"CHANNEL MANIFEST",new RectangleF(x,y,width*.67f,33),22,s.Ink,Condensed,FontStyle.Bold);
            FittedLabel(g,sc.Clock,new RectangleF(x+width*.67f,y,width*.33f,33),16,s.Label,"Consolas",FontStyle.Bold,StringAlignment.Far);
            var rows=Cells(RectangleF.FromLTRB(x,y+43,w-16,h-15),sc.Count,1,3);
            for(int i=0;i<rows.Length;i++)
            {
                Meter m=sc.M[i]; RectangleF b=rows[i]; Fill(g,b,s.Panel);
                Color tone=m.High?s.Primary:s.Secondary;
                var tag=new RectangleF(x+5,b.Y+6,width*.08f,b.Height-12);
                Fill(g,tag,m.Ready?tone:s.Rule);
                FittedLabel(g,m.Tag,tag,19,m.Ready?s.Background:s.Ink,"Consolas",FontStyle.Bold,StringAlignment.Center);
                FittedLabel(g,m.Short,new RectangleF(x+width*.11f,b.Y,width*.22f,b.Height),25,s.Ink,Condensed,FontStyle.Bold);
                var trace=new RectangleF(x+width*.34f,b.Y+b.Height*.2f,width*.22f,b.Height*.59f); PointF tip;
                if(Spark(g,m,trace,m.Ready?tone:s.Rule,2.6f,Fade(tone,35),out tip) && m.Ready) Dot(g,tone,tip.X,tip.Y,4);
                Readout(g,m,new RectangleF(x+width*.58f,b.Y+5,width*.42f-9,b.Height-10),46,s.Ink,tone,Numeral,StringAlignment.Far);
            }
        }
    }
}
