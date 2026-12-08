using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    public sealed class HouseView : Control {
        struct P {public double X,Y,Z; public P(double x,double y,double z){X=x;Y=y;Z=z;}}
        sealed class Mark {public int Kind;public PointF[] Points;public Color Fill,Edge;public float Width,Size;public double Depth;}
        StudioCase scene; LayoutResult layout;long planted;double yaw=-1.12,tilt=.43,zoom=1,cs,sn,ct,st,cx,cy,cz;
        float scale,ox,oy;bool dragging;Point anchor;
        readonly List<Mark> marks=new List<Mark>();
        static readonly Color Metal=Color.FromArgb(103,133,129),Post=Color.FromArgb(81,110,107);
        public HouseView(){DoubleBuffered=true;ResizeRedraw=true;TabStop=true;AccessibleName="Etkileşimli üç boyutlu sera";Cursor=Cursors.Hand;BackColor=Color.FromArgb(232,239,230);}
        public void ShowScene(StudioCase s,LayoutResult a){
            scene=s;layout=a;planted=new BatchCapacity(s,a,BioCatalog.Values(s).Density).Planted;
            AccessibleDescription=a.Racks+" raf · "+planted+" / "+a.Sites+" yer dolu";Invalidate();
        }
        public void Preset(int i){yaw=i==1?-Math.PI/2:-1.12;tilt=i==1?Math.PI/2-.015:i==2?.19:.43;zoom=1;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=dragging=true;anchor=e.Location;Cursor=Cursors.SizeAll;}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;yaw+=(e.X-anchor.X)*.011;tilt=Math.Max(.10,Math.Min(1.56,tilt+(e.Y-anchor.Y)*.009));anchor=e.Location;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=Capture=false;Cursor=Cursors.Hand;}
        protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);zoom=Math.Max(.55,Math.Min(3,zoom*Math.Pow(1.13,e.Delta/120.0)));Invalidate();}
        protected override bool IsInputKey(Keys key){return (key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down)||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Left)yaw-=.12;else if(e.KeyCode==Keys.Right)yaw+=.12;else if(e.KeyCode==Keys.Up)tilt=Math.Min(1.55,tilt+.10);
            else if(e.KeyCode==Keys.Down)tilt=Math.Max(.1,tilt-.10);else if(e.KeyCode==Keys.Home)Preset(0);else {base.OnKeyDown(e);return;}
            e.Handled=true;Invalidate();
        }
        double Depth(P p){return ((p.X-cx)*sn+(p.Z-cz)*cs)*ct+(p.Y-cy)*st;}
        PointF Project(P p){double dx=p.X-cx,dz=p.Z-cz;return new PointF(ox+(float)((dx*cs-dz*sn)*scale),oy+(float)(((dx*sn+dz*cs)*st-(p.Y-cy)*ct)*scale));}
        void Shape(int kind,Color fill,Color edge,float width,params P[] pts){
            var m=new Mark{Kind=kind,Fill=fill,Edge=edge,Width=width,Points=new PointF[pts.Length]};double depth=0;
            for(int i=0;i<pts.Length;i++){m.Points[i]=Project(pts[i]);depth+=Depth(pts[i]);}m.Depth=depth/pts.Length;marks.Add(m);
        }
        void Line(P a,P b,Color c,float thickness){Shape(1,Color.Empty,c,thickness,a,b);}
        void Flat(double x,double y,double z,double w,double l,Color fill,Color edge){
            Shape(0,fill,edge,.75f,new P(x,y,z),new P(x+w,y,z),new P(x+w,y,z+l),new P(x,y,z+l));
        }
        void Bed(double x,double y,double z,double w,double l,bool mushroom){
            var side=mushroom?Color.FromArgb(161,126,88):Color.FromArgb(153,178,172);
            var top=mushroom?Color.FromArgb(218,198,151):Color.FromArgb(202,217,210);float stroke=.7f;
            foreach(double xx in new[]{x,x+w})Shape(0,side,Post,stroke,new P(xx,y-.09,z),new P(xx,y,z),new P(xx,y,z+l),new P(xx,y-.09,z+l));
            foreach(double zz in new[]{z,z+l})Shape(0,side,Post,stroke,new P(x,y-.09,zz),new P(x,y,zz),new P(x+w,y,zz),new P(x+w,y-.09,zz));
            Flat(x,y,z,w,l,top,Post);
        }
        void Crop(P origin,float size,bool mushroom,int seed){
            string k=scene.Plant.Plant;
            int kind=mushroom?(scene.Fungus.Stage=="incubation"?7:3):k=="tomato"||k=="pepper"||k=="eggplant"?4:k=="leek"||k=="dill"||k=="celery"?5:2;
            marks.Add(new Mark{Kind=kind,Points=new[]{Project(origin)},Depth=Depth(origin)+.16,Size=size,
                Fill=mushroom?(seed%2==0?Color.FromArgb(177,139,99):Color.FromArgb(205,171,127)):(seed%3==0?Color.FromArgb(75,139,79):Color.FromArgb(55,121,77))});
        }
        static void DrawMark(Graphics g,Mark m){
            if(m.Kind==0){using(var b=new SolidBrush(m.Fill))g.FillPolygon(b,m.Points);if(m.Edge.A>0)using(var pen=new Pen(m.Edge,m.Width))g.DrawPolygon(pen,m.Points);return;}
            if(m.Kind==1){using(var pen=new Pen(m.Edge,m.Width)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,m.Points[0],m.Points[1]);}return;}
            float x=m.Points[0].X,y=m.Points[0].Y,k=m.Size;
            using(var b=new SolidBrush(m.Fill)){
                if(m.Kind==3||m.Kind==7){
                    using(var block=new SolidBrush(Color.FromArgb(163,137,105)))g.FillRectangle(block,x-.69f*k,y-.30f*k,1.38f*k,.46f*k);
                    if(m.Kind==7){using(var cover=new SolidBrush(Color.FromArgb(221,210,180)))g.FillEllipse(cover,x-.69f*k,y-.46f*k,1.38f*k,.42f*k);}
                    else {using(var stem=new SolidBrush(Color.FromArgb(249,234,201)))g.FillRectangle(stem,x-.16f*k,y-.85f*k,.32f*k,.6f*k);
                        g.FillPie(b,x-.72f*k,y-1.33f*k,1.44f*k,1.04f*k,180,180);}
                }else if(m.Kind==4||m.Kind==5){
                    using(var p=new Pen(m.Fill,Math.Max(.7f,k*.15f))){g.DrawLine(p,x,y,x,y-1.65f*k);g.DrawLine(p,x,y-.55f*k,x-.48f*k,y-1.2f*k);g.DrawLine(p,x,y-.42f*k,x+.58f*k,y-1.12f*k);}
                    if(m.Kind==4){g.FillEllipse(b,x-.76f*k,y-1.26f*k,.62f*k,.38f*k);g.FillEllipse(b,x+.04f*k,y-1.35f*k,.75f*k,.44f*k);
                        using(var fruit=new SolidBrush(Color.FromArgb(191,102,60)))g.FillEllipse(fruit,x+.08f*k,y-.72f*k,.42f*k,.47f*k);}
                }else{
                    g.FillEllipse(b,x-.97f*k,y-.72f*k,1.24f*k,.77f*k);g.FillEllipse(b,x-.28f*k,y-.88f*k,1.20f*k,.8f*k);
                    using(var light=new SolidBrush(Color.FromArgb(117,167,88))){g.FillEllipse(light,x-.42f*k,y-1.22f*k,.77f*k,1.03f*k);g.FillEllipse(light,x-.03f*k,y-.75f*k,.73f*k,.46f*k);}
                }
            }
        }
        void Frame(double w,double l,double e,double r){
            int frames=Math.Min(14,Math.Max(2,(int)Math.Ceiling(l/3)));Color steel=Color.FromArgb(145,104,137,132),ridge=Color.FromArgb(180,97,129,122);
            for(int i=0;i<=frames;i++){
                double z=l*i/frames;Color c=i==0||i==frames?ridge:steel;
                foreach(double x in new[]{0d,w}){Line(new P(x,0,z),new P(x,e,z),c,1.25f);Line(new P(x,e,z),new P(w/2,e+r,z),c,1.35f);}
                if(i==0||i==frames)Line(new P(0,e,z),new P(w,e,z),steel,1.0f);
            }
            foreach(double x in new[]{0d,w}){Line(new P(x,e,0),new P(x,e,l),ridge,1.6f);Line(new P(x,.03,0),new P(x,.03,l),ridge,1.1f);}
            Line(new P(w/2,e+r,0),new P(w/2,e+r,l),ridge,1.75f);
            double door=Math.Min(1.35,w*.45),dh=Math.Min(2.15,e*.84);
            Line(new P((w-door)/2,0,0),new P((w-door)/2,dh,0),Post,1.5f);Line(new P((w+door)/2,0,0),new P((w+door)/2,dh,0),Post,1.5f);
            Line(new P((w-door)/2,dh,0),new P((w+door)/2,dh,0),Post,1.5f);
        }
        static void Badge(Graphics g,string text,Font f,Color c,float x,float y){using(var b=new SolidBrush(c))g.DrawString(text,f,b,x,y);}
        void Glazing(Graphics g,params P[] p){using(var b=new SolidBrush(Color.FromArgb(65,178,208,204)))g.FillPolygon(b,p.Select(Project).ToArray());}
        void Tank(){
            if(scene.Mushroom)return;double side=Math.Pow(scene.Plant.Values["volume"]/1000,1.0/3.0);
            if(layout.FirstZ<side*1.4||layout.Rows==0||layout.Bays==0)return;
            double x=layout.FirstX,z=(layout.FirstZ-side)/2;
            var edge=Color.FromArgb(64,119,122);var face=Color.FromArgb(104,163,159);
            foreach(double xx in new[]{x,x+side})Shape(0,face,edge,1,new P(xx,.02,z),new P(xx,side,z),new P(xx,side,z+side),new P(xx,.02,z+side));
            foreach(double zz in new[]{z,z+side})Shape(0,face,edge,1,new P(x,.02,zz),new P(x,side,zz),new P(x+side,side,zz),new P(x+side,.02,zz));
            Flat(x,side,z,side,side,Color.FromArgb(150,202,198),edge);
            double dist=layout.FirstX+(layout.Rows-1)*(scene.House["rackW"]+scene.House["aisle"])+scene.House["rackW"]*.45;
            Line(new P(x+side*.5,.09,z+side/2),new P(dist,.09,z+side/2),edge,1.7f);
            for(int i=0;i<layout.Rows;i++){double xx=layout.FirstX+i*(scene.House["rackW"]+scene.House["aisle"])+scene.House["rackW"]*.45;
                Line(new P(xx,.09,z+side/2),new P(xx,.09,layout.FirstZ),edge,1.3f);}
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);if(scene==null||Width<30||Height<30)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var h=scene.House;var a=layout;double w=h["width"],l=h["length"],ev=h["eave"],r=h["rise"];
            var pine=Color.FromArgb(36,73,61);using(var bg=new LinearGradientBrush(ClientRectangle,Color.FromArgb(243,247,235),Color.FromArgb(213,229,218),100))g.FillRectangle(bg,ClientRectangle);
            cs=Math.Cos(yaw);sn=Math.Sin(yaw);ct=Math.Cos(tilt);st=Math.Sin(tilt);cx=w/2;cz=l/2;cy=(ev+r)/2;
            scale=1;ox=oy=0;var bounds=new List<PointF>();
            foreach(double z in new[]{0d,l}){bounds.Add(Project(new P(w/2,ev+r,z)));foreach(double x in new[]{0d,w}){bounds.Add(Project(new P(x,0,z)));bounds.Add(Project(new P(x,ev,z)));}}
            float x0=bounds.Min(p=>p.X),x1=bounds.Max(p=>p.X),y0=bounds.Min(p=>p.Y),y1=bounds.Max(p=>p.Y);
            scale=(float)(zoom*Math.Min(Math.Max(16,Width-42)/(x1-x0),Math.Max(16,Height-64)/(y1-y0)));
            ox=Width*.5f-(x0+x1)*scale/2;oy=Height*.51f-(y0+y1)*scale/2;
            var ground=new[]{new P(0,0,0),new P(w,0,0),new P(w,0,l),new P(0,0,l)}.Select(Project).ToArray();
            using(var shadow=new SolidBrush(Color.FromArgb(42,69,91,73)))g.FillPolygon(shadow,ground.Select(p=>new PointF(p.X+5,p.Y+7)).ToArray());
            using(var baseColor=new SolidBrush(Color.FromArgb(213,218,198)))g.FillPolygon(baseColor,ground);using(var p=new Pen(Color.FromArgb(143,159,142),1.4f))g.DrawPolygon(p,ground);
            using(var grid=new Pen(Color.FromArgb(90,168,182,163),.7f)){
                double pitch=Math.Max(1,Math.Ceiling(Math.Max(w,l)/36));for(double x=pitch;x<w;x+=pitch)g.DrawLine(grid,Project(new P(x,0,0)),Project(new P(x,0,l)));
                for(double z=pitch;z<l;z+=pitch)g.DrawLine(grid,Project(new P(0,0,z)),Project(new P(w,0,z)));
            }
            double farX=sn>=0?0:w,farZ=cs>=0?0:l;
            Glazing(g,new P(farX,0,0),new P(farX,ev,0),new P(farX,ev,l),new P(farX,0,l));
            Glazing(g,new P(0,0,farZ),new P(w,0,farZ),new P(w,ev,farZ),new P(w/2,ev+r,farZ),new P(0,ev,farZ));
            marks.Clear();Frame(w,l,ev,r);Tank();
            bool fungus=scene.Mushroom;
            bool lit=scene.Devices.Any(d=>d.Role=="lamp"&&d.Count>0)&&(fungus?(scene.Fungus.Lamp!="dark"&&scene.Fungus.Lamp!="indirect"):scene.Plant.Lamp!="day");
            int rowStep=Math.Max(1,(int)Math.Ceiling(a.Rows/8.0)),bayStep=Math.Max(1,(int)Math.Ceiling(a.Bays/6.0)),tierStep=Math.Max(1,(int)Math.Ceiling(a.Tiers/4.0));
            int laneStep=Math.Max(1,(int)Math.Ceiling(a.Lanes/5.0)),sampleCap=a.Racks*a.Tiers>24?4:10;
            int posStep=Math.Max(1,(int)Math.Ceiling(a.Positions/(double)sampleCap));
            int samples=SampleCount(a.Rows,rowStep)*SampleCount(a.Bays,bayStep)*SampleCount(a.Tiers,tierStep)*SampleCount(a.Lanes,laneStep)*SampleCount(a.Positions,posStep);
            long occupiedSamples=a.Sites==0?0:(planted*samples+a.Sites-1)/a.Sites;
            long remainder=samples/2;
            for(int row=0;row<a.Rows;row+=rowStep)for(int bay=0;bay<a.Bays;bay+=bayStep){
                double x=a.FirstX+row*(h["rackW"]+h["aisle"]),z=a.FirstZ+bay*(h["rackL"]+h["aisle"]),rw=h["rackW"],rl=h["rackL"];
                double top=a.Tiers==0?0:h["base"]+(a.Tiers-1)*h["pitch"];
                if(a.Tiers>0)foreach(double xx in new[]{x,x+rw})foreach(double zz in new[]{z,z+rl})Line(new P(xx,0,zz),new P(xx,top,zz),Post,1.7f);
                for(int level=0;level<a.Tiers;level+=tierStep){
                    double y=h["base"]+level*h["pitch"];int strips=a.Racks*a.Tiers>40?4:Math.Max(2,Math.Min(16,(int)Math.Ceiling(rl/.6)));
                    for(int j=0;j<strips;j++)Bed(x,y,z+j*rl/strips,rw,rl/strips,fungus);
                    for(int lane=0;lane<a.Lanes;lane+=laneStep){
                        double xx=x+rw/2+(lane-(a.Lanes-1)/2.0)*h["lanePitch"];
                        if(!fungus){var trough=scene.Plant.System=="drip"?Color.FromArgb(145,119,91):scene.Plant.System=="dwc"?Color.FromArgb(114,164,173):Color.FromArgb(221,233,224);
                            for(int j=0;j<strips;j++)Flat(xx-h["lanePitch"]*.30,y+.035,z+j*rl/strips,h["lanePitch"]*.6,rl/strips,trough,Color.FromArgb(110,113,137,134));}
                        for(int pos=0;pos<a.Positions;pos+=posStep){
                            // Distribute the occupied fraction across the sampled drawing positions.
                            remainder+=occupiedSamples;if(remainder<samples)continue;remainder-=samples;
                            double zz=z+rl/2+(pos-(a.Positions-1)/2.0)*h["spacing"];
                            float symbol=(float)Math.Max(1,Math.Min(scale*h["plantH"]*.73,scale*h["lanePitch"]*.78));Crop(new P(xx,y+.055,zz),symbol,fungus,row+lane+pos);
                        }
                    }
                    if(lit){double ly=y+a.Clearance;Line(new P(x+rw*.5,ly,z+.14*rl),new P(x+rw*.5,ly,z+.86*rl),Color.FromArgb(197,162,87),2f);}
                }
            }
            marks.Sort((u,v)=>u.Depth.CompareTo(v.Depth));foreach(var m in marks)DrawMark(g,m);
            using(var small=Style.Font(12,true))using(var normal=Style.Font(12)){
                Badge(g,ClimateCatalog.For(scene.City).Name.ToUpper(Model.Culture)+"   /   "+(fungus?"MANTAR SERASI":"ÜRETİM SERASI"),small,pine,14,10);
                string tag=Model.F(w)+" × "+Model.F(l)+" m";var size=g.MeasureString(tag,small);
                Badge(g,tag,small,pine,Width-size.Width-14,10);
                Badge(g,"Sürükle: döndür   ·   Tekerlek: yakınlaştır",normal,Style.Muted,12,Height-24);
                if(samples<a.Sites){string msg="Seyreltilmiş görünüm";Badge(g,msg,normal,Style.Muted,Width-g.MeasureString(msg,normal).Width-10,Height-24);}
            }
        }
        static int SampleCount(int count,int step){return (count+step-1)/step;}
    }
    public sealed class TemperatureChart : Control {
        EnergyResult data; double target;
        public TemperatureChart(){DoubleBuffered=true;ResizeRedraw=true;AccessibleName="Günlük iç ve dış sıcaklık grafiği";}
        public void Set(EnergyResult r,double t){data=r;target=t;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);if(data==null||Width<110||Height<68)return;var g=e.Graphics;g.Clear(Color.White);g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=42,y=23,w=Width-64,h=Height-51;double lo=5*Math.Floor(Math.Min(target,Math.Min(data.Outdoor.Min(),data.Indoor.Min()))/5),hi=5*Math.Ceiling(Math.Max(target,Math.Max(data.Outdoor.Max(),data.Indoor.Max()))/5);
            if(hi-lo<5)hi=lo+5;Func<double,float> screen=v=>(float)(y+h-h*(v-lo)/(hi-lo));
            using(var f=Style.Font(11))using(var muted=new SolidBrush(Style.Muted))using(var line=new Pen(Style.Line)){
                for(int i=0;i<=4;i++){double v=lo+(hi-lo)*i/4;float yy=screen(v);g.DrawLine(line,x,yy,x+w,yy);g.DrawString(Model.F(Math.Round(v,1))+"°",f,muted,1,yy-7);}
                for(int i=0;i<=4;i++)g.DrawString((6*i).ToString("00"),f,muted,x+w*i/4-7,y+h+3);
                using(var set=new Pen(Color.FromArgb(186,137,52),1.5f)){set.DashStyle=DashStyle.Dash;g.DrawLine(set,x,screen(target),x+w,screen(target));}
                foreach(bool inside in new[]{false,true})using(var p=new Pen(inside?Style.Green:Color.FromArgb(71,136,162),inside?2.6f:1.8f)){
                    var series=inside?data.Indoor:data.Outdoor;g.DrawLines(p,series.Select((v,i)=>new PointF(x+w*i/96f,screen(v))).ToArray());
                }
                g.DrawString("Sera içi",f,Brushes.DarkGreen,x,2);g.DrawString("Dış ortam",f,Brushes.SteelBlue,x+58,2);g.DrawString("Hedef",f,Brushes.DarkGoldenrod,x+132,2);
            }
        }
    }
}
