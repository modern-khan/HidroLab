using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    static class Style {
        public static readonly Color Ink=Color.FromArgb(31,51,39), Green=Color.FromArgb(39,99,65), Muted=Color.FromArgb(80,101,87),
            Paper=Color.FromArgb(244,247,240), Line=Color.FromArgb(214,225,212);
        public static Font Font(float px,bool bold=false) {return new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        public static Label Label(string text,float size,bool bold=false) {
            return new Label{Text=text,ForeColor=bold?Ink:Muted,Font=Font(size,bold),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Dock=DockStyle.Fill};
        }
        public static Button Button(string text,bool solid=false) {
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,AutoSize=false,Height=34,Width=118,Font=Font(13,true),
                BackColor=solid?Green:Color.White,ForeColor=solid?Color.White:Green,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
            b.FlatAppearance.BorderColor=solid?Green:Line;return b;
        }
        public static TableLayoutPanel Table(int cols,int rows) {
            return new TableLayoutPanel{ColumnCount=cols,RowCount=rows,Dock=DockStyle.Fill,Padding=Padding.Empty,Margin=Padding.Empty};
        }
        public static void Column(TableLayoutPanel t,float percent){t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,percent));}
        public static void Row(TableLayoutPanel t,float px){t.RowStyles.Add(new RowStyle(px<0?SizeType.Percent:SizeType.Absolute,px<0?100:px));}
        public static ComboBox Select(IEnumerable<KeyValuePair<string,string>> items,string selected){
            var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,Font=Font(15),DisplayMember="Value",ValueMember="Key",BackColor=Color.White};
            combo.BindingContext=new BindingContext();combo.DataSource=items.ToList();combo.SelectedValue=selected;return combo;
        }
        public static int Pct(double fraction){return (int)Math.Round(100*fraction,MidpointRounding.AwayFromZero);}
    }
    sealed class Diagram : Control {
        Bitmap picture;
        string tag;
        public Diagram(){DoubleBuffered=true;ResizeRedraw=true;AccessibleName="Yetiştirme sistemi şeması";}
        public void SelectSystem(Scenario s){
            var id=(Model.Data.plants[s.Plant].visual??s.Plant)+"-"+s.System;if(tag==id)return;
            using(var stream=Model.Resource(id+".png")??Model.Resource("lettuce-"+s.System+".png")) using(var bitmap=new Bitmap(stream)) {
                if(picture!=null)picture.Dispose();picture=new Bitmap(bitmap);
            }
            tag=id;Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Color.FromArgb(235,242,230));
            using(var pen=new Pen(Color.FromArgb(218,229,214))){
                for(int x=0;x<Width;x+=20)g.DrawLine(pen,x,0,x,Height);
                for(int y=0;y<Height;y+=20)g.DrawLine(pen,0,y,Width,y);
            }
            if(picture!=null){
                var scale=Math.Min((Width-16f)/picture.Width,(Height-7f)/picture.Height);
                if(scale>0){float w=picture.Width*scale,h=picture.Height*scale;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(picture,(Width-w)/2,(Height-h)/2,w,h);}
            }
        }
        protected override void Dispose(bool disposing){if(disposing&&picture!=null)picture.Dispose();base.Dispose(disposing);}
    }
    sealed class ScoreView : Control {
        public Result Data;
        public ScoreView(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;AccessibleName="Uygunluk analizi";}
        protected override void OnPaint(PaintEventArgs e) {
            if(Data==null)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            if(Data.Error!=null){TextRenderer.DrawText(g,"Ölçüm aralığını kontrol edin",Font,ClientRectangle,Style.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
            var accent=Data.Total>=85?Style.Green:Data.Total>=60?Color.FromArgb(166,123,47):Color.FromArgb(167,88,64);
            int d=Math.Min(100,Math.Max(58,Math.Min(Width/3,Height-24)));int x=8,y=(Height-d)/2;
            using(var pen=new Pen(Style.Line,8))g.DrawEllipse(pen,x+4,y+4,d-8,d-8);
            using(var pen=new Pen(accent,8))if(Data.Total>0)g.DrawArc(pen,x+4,y+4,d-8,d-8,-90,Data.Total*3.6f);
            using(var number=Style.Font(d*.29f,true))
                TextRenderer.DrawText(g,Data.Total+"/100",number,new Rectangle(x,y,d,d),Style.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            int start=x+d+16, width=Width-start-12, top=(Height-94)/2;
            Color[] colors={Style.Green,Color.FromArgb(99,151,168),Color.FromArgb(186,146,68)};
            using(var font=Style.Font(13)){
                for(int i=0;i<3;i++){
                    int row=top+32*i;
                    TextRenderer.DrawText(g,Model.Groups[i],font,new Rectangle(start,row,width,20),Style.Ink,TextFormatFlags.Left|TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g,"%"+Style.Pct(Data.Groups[i]),font,new Rectangle(start,row,width,20),Style.Ink,TextFormatFlags.Right|TextFormatFlags.NoPadding);
                    using(var bg=new SolidBrush(Style.Line))g.FillRectangle(bg,start,row+21,width,5);
                    using(var br=new SolidBrush(colors[i]))g.FillRectangle(br,start,row+21,(float)(width*Data.Groups[i]),5);
                }
            }
        }
    }
    public sealed class MainForm : Form {
        Scenario state=Model.Initial(); Result result;
        readonly ComboBox plants,systems;
        readonly Diagram diagram=new Diagram(); readonly ScoreView score=new ScoreView();
        readonly TabControl tabs=new TabControl();
        readonly Label stage=Style.Label("",13),metrics=Style.Label("",14,true),limiter=Style.Label("",13),note=Style.Label("",13);
        readonly FlowLayoutPanel fields=new FlowLayoutPanel();
        bool rebuilding;
        public Scenario ActiveScenario {get{return state;}}
        public MainForm():this(Model.Initial()){}
        public MainForm(Scenario scenario){
            state=scenario;
            Text="HidroLab · Topraksız tarım simülatörü";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode=AutoScaleMode.None;Font=Style.Font(14);BackColor=Style.Paper;
            StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(770,550);
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;Size=new Size(Math.Min(1180,work.Width),Math.Min(835,work.Height));
            var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};Controls.Add(scroll);
            var root=Style.Table(1,4);root.Dock=DockStyle.None;root.BackColor=Style.Paper;
            scroll.Controls.Add(root);scroll.Resize+=(sender,e)=>{root.Size=new Size(Math.Max(735,scroll.ClientSize.Width-(scroll.ClientSize.Height<675?19:0)),Math.Max(675,scroll.ClientSize.Height));};
            Style.Column(root,100);Style.Row(root,62);Style.Row(root,88);Style.Row(root,285);Style.Row(root,-1);
            var header=Style.Table(4,1);header.BackColor=Style.Green;header.Padding=new Padding(20,9,16,9);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));Style.Column(header,100);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,132));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,148));
            var brand=Style.Label("HidroLab",26,true);brand.ForeColor=Color.White;header.Controls.Add(brand,0,0);
            var sub=Style.Label("Topraksız tarım simülatörü",15);sub.ForeColor=Color.FromArgb(224,238,221);header.Controls.Add(sub,1,0);
            Button load=Style.Button("Senaryo aç"),save=Style.Button("Senaryoyu kaydet");load.Dock=save.Dock=DockStyle.Fill;
            header.Controls.Add(load,2,0);header.Controls.Add(save,3,0);root.Controls.Add(header,0,0);
            load.Click+=(o,e)=>OpenScenario();save.Click+=(o,e)=>SaveScenario();
            var selectors=Style.Table(3,2);selectors.Padding=new Padding(18,8,18,6);Style.Column(selectors,31);Style.Column(selectors,36);Style.Column(selectors,33);
            Style.Row(selectors,23);Style.Row(selectors,-1);
            selectors.Controls.Add(Style.Label("Seçili bitki",13,true),0,0);selectors.Controls.Add(Style.Label("Yetiştirme sistemi",13,true),1,0);selectors.Controls.Add(Style.Label("Gelişim evresi",13,true),2,0);
            plants=Style.Select(Model.Data.plants.OrderBy(k=>k.Value.name,StringComparer.Create(Model.Culture,false)).Select(k=>new KeyValuePair<string,string>(k.Key,k.Value.name)),state.Plant);
            systems=Style.Select(Model.Data.systems,state.System);plants.AccessibleName="Seçili bitki";systems.AccessibleName="Yetiştirme sistemi";selectors.Controls.Add(plants,0,1);selectors.Controls.Add(systems,1,1);
            stage.TextAlign=ContentAlignment.TopLeft;stage.Padding=new Padding(0,4,0,0);selectors.Controls.Add(stage,2,1);root.Controls.Add(selectors,0,1);
            var overview=Style.Table(2,1);overview.Padding=new Padding(16,0,16,10);Style.Column(overview,53);Style.Column(overview,47);
            var left=Style.Table(1,3);left.Margin=new Padding(0,0,6,0);left.BackColor=Color.White;Style.Row(left,32);Style.Row(left,-1);Style.Row(left,33);
            left.Controls.Add(Title("Sistem görünümü"),0,0);diagram.Dock=DockStyle.Fill;left.Controls.Add(diagram,0,1);metrics.Padding=new Padding(10,0,0,0);left.Controls.Add(metrics,0,2);overview.Controls.Add(left,0,0);
            var right=Style.Table(1,4);right.Margin=new Padding(6,0,0,0);right.Padding=new Padding(8,0,8,4);right.BackColor=Color.White;
            Style.Row(right,32);Style.Row(right,-1);Style.Row(right,48);Style.Row(right,35);
            right.Controls.Add(Title("Uygunluk analizi"),0,0);score.Dock=DockStyle.Fill;right.Controls.Add(score,0,1);limiter.Padding=new Padding(6,0,4,0);right.Controls.Add(limiter,0,2);
            var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
            Button detail=Style.Button("Analiz detayları"),compare=Style.Button("Bitkileri karşılaştır");compare.Width=148;
            detail.Height=compare.Height=28;actions.Controls.Add(detail);actions.Controls.Add(compare);right.Controls.Add(actions,0,3);
            detail.Click+=(o,e)=>ShowDetails();compare.Click+=(o,e)=>Compare();overview.Controls.Add(right,1,0);root.Controls.Add(overview,0,2);
            var editor=Style.Table(1,2);editor.Padding=new Padding(16,0,16,12);Style.Row(editor,36);Style.Row(editor,-1);
            var editorTitle=Style.Table(2,1);Style.Column(editorTitle,100);editorTitle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,185));
            editorTitle.Controls.Add(Style.Label("Simülasyon parametreleri",18,true),0,0);var method=Style.Button("Yöntem ve kaynaklar");method.Dock=DockStyle.Fill;editorTitle.Controls.Add(method,1,0);method.Click+=(o,e)=>Method();
            editor.Controls.Add(editorTitle,0,0);tabs.Dock=DockStyle.Fill;tabs.Font=Style.Font(14);tabs.Padding=new Point(12,5);
            foreach(var title in new[]{"Su koşulları","Mineraller","İklim","Gübreler","Aydınlatma"})tabs.TabPages.Add(new TabPage(title){BackColor=Color.White,Padding=new Padding(8)});
            editor.Controls.Add(tabs,0,1);root.Controls.Add(editor,0,3);
            fields.Dock=DockStyle.Fill;fields.AutoScroll=true;fields.BackColor=Color.White;fields.WrapContents=true;fields.SizeChanged+=(o,e)=>SizeFields();
            note.Dock=DockStyle.Top;note.Height=40;note.Padding=new Padding(5,0,0,0);
            tabs.SelectedIndexChanged+=(o,e)=>BuildFields();
            plants.SelectedValueChanged+=(o,e)=>{if(!rebuilding&&plants.SelectedValue is string){state.Plant=(string)plants.SelectedValue;BuildFields();}};
            systems.SelectedValueChanged+=(o,e)=>{if(!rebuilding&&systems.SelectedValue is string){state.System=(string)systems.SelectedValue;BuildFields();}};
            Shown+=(o,e)=>{
                root.Size=new Size(Math.Max(735,scroll.ClientSize.Width-(scroll.ClientSize.Height<675?19:0)),Math.Max(675,scroll.ClientSize.Height));
                tabs.SelectedIndex=4;
                BuildFields();
            };
        }
        static Label Title(string text){var label=Style.Label(text,16,true);label.Padding=new Padding(9,0,0,0);return label;}
        public int CurrentScore {get{return result.Total;}}
        void RefreshResult(){
            result=Model.Evaluate(state);var plant=Model.Data.plants[state.Plant];var v=state.Values;
            stage.Text=plant.stage+"  ·  "+plant.latin+(plant.visual==null?"":"  ·  Temsili sistem çizimi");diagram.SelectSystem(state);score.Data=result;score.Invalidate();
            score.AccessibleDescription="%"+result.Total+" uygunluk";
            metrics.Text="Su  "+Model.F(v["water"])+" °C      •      pH  "+Model.F(v["ph"])+"      •      EC  "+Model.F(v["ec"])+" mS/cm";
            if(result.Error!=null){limiter.Text=result.Error;score.AccessibleDescription=result.Error;}
            else {var w=result.Worst;limiter.Text=w.Score>=1?"Tüm koşullar değerlendirme hedeflerinde.":"En sınırlayıcı koşul: "+w.Name+"\nMevcut "+Model.F(w.Value)+" "+w.Unit+"   ·   Hedef "+w.Target;}
            switch(tabs.SelectedIndex){
                case 0:note.Text="Karışım sonrası ölçülen su değerlerini girin.";break;
                case 1:note.Text="Gübre eklemeden önce sudaki element derişimleri (mg/L). Analiz, eklenen gübreleri de içerir.";break;
                case 2:note.Text="Ortam sensörü değerlerini girin. Tür ve sera referansları Analiz detayları ekranındadır.";break;
                case 3:note.Text="Karışım sonrası (mg/L)     "+string.Join("     ·     ",Model.Minerals.Select(k=>k+"  "+Model.F(Model.Nutrient(state,k))));break;
                case 4:
                    note.Height=66;
                    note.Text=result.Error??("Bitki hizasında PPFD  "+Model.F(result.PPFD)+" µmol/m²/s     •     Toplam DLI  "+Model.F(result.DLI)+" mol/m²/gün     •     Hedef  "+result.Items.Last().Target+"\n"+plant.dliNote+"\n"+LightingDuration(plant));
                    break;
            }
            if(tabs.SelectedIndex!=4)note.Height=40;
        }
        string LightingDuration(Plant plant){
            if(state.Lamp=="day")return "Gün ışığında süre ve PPFD için aydınlık dönemin ortalamasını kullanın.";
            double remaining=Math.Max(0,plant.dli[0]-state.Values["solar"]);
            if(remaining==0)return "Doğal ışık, günlük hedefin alt sınırını karşılıyor.";
            if(result.PPFD<=0)return "Lambanın bitkiye ulaşan foton akısı sıfır.";
            double hours=remaining/(result.PPFD*.0036);
            return hours>24?"Bu şiddette lamba 24 saat açık kalsa bile günlük alt hedefe ulaşılamıyor.":"Günlük alt hedef için gereken lamba süresi: "+Model.F(hours)+" saat (yalnızca ışık miktarı hesabı).";
        }
        void BuildFields(){
            if(tabs.SelectedTab==null)return;
            RefreshResult();fields.SuspendLayout();
            try {
                foreach(Control c in fields.Controls.Cast<Control>().ToArray())c.Dispose();
                var page=tabs.SelectedTab;page.Controls.Add(fields);page.Controls.Add(note);fields.BringToFront();
                List<string> keys;
                switch(tabs.SelectedIndex){
                    case 0:keys=new List<string>{"ph","ec","water","oxygen","alk"};if(state.System=="nft")keys.Add("flow");if(state.System=="drip")keys.AddRange(new[]{"moisture","drain"});break;
                    case 1:keys=Model.Minerals.ToList();break;
                    case 2:keys=new List<string>{"air","humidity"};break;
                    case 3:keys=new List<string>{"volume"};keys.AddRange(Model.Data.salts.Keys);break;
                    default:
                        keys=new List<string>{"lamp","mode"};
                        if(state.LightMode=="point"||state.LightMode=="map")keys.AddRange(new[]{"distance","reference"});
                        keys.Add(state.LightMode=="lux"?"lux":"ppfd");
                        if(state.LightMode=="map")keys.AddRange(new[]{"farDistance","farPPFD"});
                        if(state.LightMode=="point"||state.LightMode=="map")keys.Add("dimmer");
                        keys.Add("hours");if(state.Lamp!="day")keys.Add("solar");break;
                }
                foreach(var k in keys)fields.Controls.Add(FieldCard(k));
                SizeFields();
            } finally {fields.ResumeLayout(true);}
        }
        void SizeFields(){
            int width=Math.Max(210,(fields.ClientSize.Width-24)/Math.Max(1,Math.Min(3,fields.ClientSize.Width/225))-8);
            foreach(Control field in fields.Controls)field.Width=width;
        }
        Control FieldCard(string key){
            var box=new Panel{Size=new Size(210,88),Margin=new Padding(4),Padding=new Padding(9,4,8,3),BackColor=Style.Paper};
            bool choice=key=="lamp"||key=="mode";var f=choice?null:Model.Field(key);var name=key=="lamp"?"Işık kaynağı":key=="mode"?"Ölçüm yöntemi":(string)f[0];
            var label=Style.Label(name,14,true);label.Dock=DockStyle.None;label.SetBounds(9,4,195,21);box.Controls.Add(label);
            var hint=Style.Label("",12);hint.Dock=DockStyle.None;hint.SetBounds(9,59,196,24);box.Controls.Add(hint);
            label.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;hint.Anchor=label.Anchor;
            if(choice){
                var select=key=="lamp"?Style.Select(Model.Data.lamps.Select(k=>new KeyValuePair<string,string>(k.Key,(string)k.Value[0])),state.Lamp):Style.Select(Model.LightModes(state.Lamp),state.LightMode);
                select.Dock=DockStyle.None;select.SetBounds(9,29,190,25);select.AccessibleName=name;box.Controls.Add(select);
                select.Anchor=label.Anchor;
                select.SelectionChangeCommitted+=(o,e)=>{
                    if(key=="lamp"){state.Lamp=(string)select.SelectedValue;if(!Model.LightModes(state.Lamp).ContainsKey(state.LightMode))state.LightMode="sensor";}
                    else state.LightMode=(string)select.SelectedValue;
                    BuildFields();
                };
                hint.Text=key=="lamp"?"Spektrum ve armatür geometrisi":"Verinin alındığı konum ve birim";return box;
            }
            var input=new NumericUpDown{Font=Style.Font(16,true),AccessibleName=name,DecimalPlaces=Model.Number(f[4])<1?1:0,
                Minimum=(decimal)Model.Number(f[2]),Maximum=(decimal)Model.Number(f[3]),Increment=(decimal)Model.Number(f[4]),Value=(decimal)state.Values[key]};
            input.SetBounds(9,29,105,28);box.Controls.Add(input);
            var unit=Style.Label((string)f[1],13);unit.Dock=DockStyle.None;unit.SetBounds(119,30,80,26);box.Controls.Add(unit);
            var item=result.Items.FirstOrDefault(i=>i.Key==key);
            if(item!=null)hint.Text="Hedef  "+item.Target;
            else if(Model.Data.salts.ContainsKey(key))hint.Text=string.Join("  ·  ",Model.Data.salts[key].parts.Select(k=>k.Key+" %"+Model.F(100*k.Value)));
            else hint.Text=FieldHint(key);
            input.ValueChanged+=(o,e)=>{state.Values[key]=(double)input.Value;RefreshResult();};return box;
        }
        string FieldHint(string key){
            switch(key){
                case "distance":return "Işık yüzeyinden bitki tepesine";
                case "reference":return "İlk PPFD ölçümünün yüksekliği";
                case "farDistance":return "İlk ölçümden daha uzak bir nokta";
                case "farPPFD":return "İkinci yükseklikte, tam çıkışta";
                case "ppfd":return state.LightMode=="sensor"?"Bitki tepesinde, süre boyunca ortalama":"İlk yükseklikte, tam çıkışta";
                case "solar":return "Lamba kapalıyken ölçülen doğal günlük ışık";
                case "dimmer":return "Tam çıkışa göre foton akısı";
                case "hours":return "Günlük ışık süresi";
                case "lux":return "Süre boyunca ortalama aydınlık";
                case "volume":return "Son çözelti hacmi";
                case "moisture":return "Substrata özgü ölçüm · bilgi amaçlı";
                case "drain":return "Drenaj hacmi / verilen su · %";
                default:return "";
            }
        }
        void SaveScenario(){
            using(var d=new SaveFileDialog{Filter="HidroLab senaryosu (*.hidro)|*.hidro",AddExtension=true,DefaultExt="hidro",FileName=Model.Data.plants[state.Plant].name+" - "+state.System.ToUpperInvariant()}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                try{Model.Save(d.FileName,state);Text="HidroLab · "+Path.GetFileNameWithoutExtension(d.FileName);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Kayıt başarısız");}
            }
        }
        void OpenScenario(){
            using(var d=new OpenFileDialog{Filter="HidroLab senaryosu (*.hidro)|*.hidro"}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    var loaded=Model.Load(d.FileName);rebuilding=true;state=loaded;
                    try{plants.SelectedValue=state.Plant;systems.SelectedValue=state.System;}finally{rebuilding=false;}
                    BuildFields();Text="HidroLab · "+Path.GetFileNameWithoutExtension(d.FileName);
                }catch(Exception ex){MessageBox.Show(this,ex.Message,"Senaryo açılamadı");}
            }
        }
        static DataGridView Grid(string[] columns){
            var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
            grid.AlternatingRowsDefaultCellStyle.BackColor=Style.Paper;grid.DefaultCellStyle.SelectionBackColor=Style.Green;
            foreach(var col in columns)grid.Columns.Add(col,col);grid.RowTemplate.Height=28;return grid;
        }
        static Form Dialog(string title){
            return new Form{Text=title,Font=Style.Font(14),StartPosition=FormStartPosition.CenterParent,Size=new Size(780,550),MinimumSize=new Size(560,350),
                BackColor=Color.White,ShowInTaskbar=false,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Padding=new Padding(12)};
        }
        void Compare(){
            if(result.Error!=null){MessageBox.Show(this,result.Error,"Aydınlatma ölçümü");return;}
            using(var d=Dialog("Bitki profilleri · Aynı koşullarda karşılaştırma")){
                var grid=Grid(new[]{"Bitki","Grup","Evre","Uygunluk"});d.Controls.Add(grid);
                var search=new TextBox{Dock=DockStyle.Top,Font=Style.Font(15)};d.Controls.Add(search);
                var caption=Style.Label("Bitki ara · Türkçe veya bilimsel ad",14,true);caption.Dock=DockStyle.Top;caption.Height=28;d.Controls.Add(caption);
                var apply=Style.Button("Seçili bitkiyi simülatörde aç",true);apply.Dock=DockStyle.Bottom;d.Controls.Add(apply);
                Action fill=()=>{
                    grid.Rows.Clear();var query=search.Text.Trim();
                    var list=Model.Data.plants.Select(p=>new {p.Key,P=p.Value,R=Model.Evaluate(state,p.Key)}).OrderByDescending(p=>p.R.Total).ThenBy(p=>p.P.name);
                    foreach(var p in list)if(Model.Culture.CompareInfo.IndexOf(p.P.name+" "+p.P.latin,query,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0)
                        grid.Rows[grid.Rows.Add(p.P.name,p.P.group,p.P.stage,"%"+p.R.Total)].Tag=p.Key;
                    apply.Enabled=grid.Rows.Count>0;
                };
                search.TextChanged+=(o,e)=>fill();fill();apply.Click+=(o,e)=>{if(grid.CurrentRow!=null){plants.SelectedValue=(string)grid.CurrentRow.Tag;d.Close();}};
                grid.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0)apply.PerformClick();};d.ShowDialog(this);
            }
        }
        void ShowDetails(){
            if(result.Error!=null){MessageBox.Show(this,result.Error,"Aydınlatma ölçümü");return;}
            using(var d=Dialog("Analiz detayları · "+Model.Data.plants[state.Plant].name)){
                var grid=Grid(new[]{"Değişken","Mevcut","Hedef","Uyum","Referans"});
                grid.Columns[4].FillWeight=225;grid.Columns[3].FillWeight=45;
                grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
                foreach(var i in result.Items.OrderBy(v=>v.Score))grid.Rows.Add(i.Name,Model.F(i.Value)+" "+i.Unit,i.Target,"%"+Style.Pct(i.Score),Model.Data.sources[i.Source][0]+(i.Key=="dli"?" · "+Model.Data.plants[state.Plant].dliNote:""));
                d.Controls.Add(grid);d.ShowDialog(this);
            }
        }
        void Method(){
            using(var d=Dialog("Hesaplama yöntemi ve kaynaklar")){
                var text=new RichTextBox{ReadOnly=true,Dock=DockStyle.Fill,BackColor=Color.White,BorderStyle=BorderStyle.None,Font=Style.Font(15),DetectUrls=false,Text=
                    "HidroLab bir referansa uyum puanı hesaplar. Analiz detaylarında her değişkenin sayısal hedefini ve dayandığı yayını görebilirsiniz. Tür verisi bulunan alanlarda o türün ölçümleri, diğerlerinde yayımlanmış karma sera veya çözelti referansları kullanılır.\n\n"+
                    "AYDINLATMA\nYaprak hizasında PPFD veya lüks seçerken aydınlatma süresindeki ortalamayı girin. Yapay aydınlatmada yalnız lambadan gelen ışığı girin. Doğal DLI alanı, bitkiye ulaşan güneş ışığını ayrıca ekler. Toplam DLI = PPFD × süre × 0,0036 + doğal DLI. Gün ışığı tek başına seçildiğinde ek katkı sıfırdır.\n\n"+
                    "Mesafe: Panel veya çubuk için aynı konumda, aynı ölçüm düzeninde ve tam çıkışta iki farklı yükseklikte PPFD ölçün. Uygulama aradaki yüksekliklerde doğrusal ara değer hesaplar. Bu bir ölçüm yaklaşımıdır. Noktasal kaynak modunda referans PPFD × (referans mesafe / lamba–bitki mesafesi)² uygulanır. Bu yaklaşım, armatürün boyutlarına kıyasla uzak ve tek kaynaklı düzen içindir. Işık çıkış oranı, tam güce göre ölçülen foton akısı yüzdesidir.\n\n"+
                    "LED ve seramik metal halojenür seçimlerinde PPFD kullanılır. Diğer kaynaklarda lüks dönüşümleri Alaska Üniversitesi Tablo 13 değerlerine dayanır. Aynı PPFD ve süre aynı DLI verir. Model spektruma bağlı renklenme ve çiçeklenme tepkilerini kapsamaz.\n\n"+
                    "SU VE BESİN\nGübre katkısı (mg/L) = gram × element kütle oranı × 1000 / son hacim (L). MKP 0-52-34 ve potasyum nitrat 13-0-44 için oksit etiketleri element P ve K'ya çevrilir. Epsom tuzu MgSO₄·7H₂O kabul edilir. Çözelti pH ve EC değerlerini karışımdan sonra, alkaliniteyi ham suda ölçün. NFT debisi PVC kanal referansıdır. Drenaj domatesin damla sulama profilinde değerlendirilir. Hacimsel substrat nemi karşılaştırma amaçlı kaydedilir.\n\n"+
                    "PUANIN YORUMU\nHedef içindeki değişken 100 puandır. Hedef dışındaki uzaklık, yazılıma tanımlanan toleransa göre doğrusal olarak puanı azaltır. Grup puanı bireysel puanların ortalaması ile en düşük puanın ortalamasıdır. Su ve besin %45, iklim %30, ışık %25 ağırlıkla birleşir. Sonuç en düşük değişkenin 0–1 ölçeğindeki puanının kareköküyle çarpılır. Ağırlıklar, toleranslar ve ekrandaki ilk ölçümler simülasyon tercihleridir. Puan verim olasılığı olarak doğrulanmamıştır.\n\n"+
                    "KAYNAKLAR\n"+string.Join("\n\n",Model.Data.sources.Values.Select(s=>s[0]+"\n"+s[1]))};
                text.DetectUrls=true;
                text.LinkClicked+=(o,e)=>{if(Model.Data.sources.Values.Any(s=>s[1]==e.LinkText)){
                    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.LinkText){UseShellExecute=true});}
                    catch(System.ComponentModel.Win32Exception){MessageBox.Show(d,"Bağlantıyı kopyalayıp tarayıcınızda açabilirsiniz.","Kaynak bağlantısı");}
                }};
                d.Controls.Add(text);d.ShowDialog(this);
            }
        }
    }
}




