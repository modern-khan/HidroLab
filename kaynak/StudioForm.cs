using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm : Form {
        StudioCase s=new StudioCase();LayoutResult layout;EnergyResult energy;Result crop;DayFit fit;bool binding;
        readonly Color forest=Color.FromArgb(30,69,55);
        readonly TabControl tabs=new TabControl();readonly ComboBox mode=new ComboBox(),species=new ComboBox(),system=new ComboBox(),stage=new ComboBox(),month=new ComboBox(),cityBox=new ComboBox();
        readonly TabPage planPage=new TabPage("Sera planı"),harvestPage=new TabPage("Hasat planı"),climatePage=new TabPage("İklim ve enerji"),
            devicePage=new TabPage("Cihazlar"),culturePage=new TabPage("Yetiştirme"),auditPage=new TabPage("İnceleme");
        readonly HouseView scene=new HouseView();readonly TemperatureChart chart=new TemperatureChart();
        readonly Button planCapital=Style.Button("Başlangıç yatırımı");
        readonly Button fitPlan=Style.Button("Sığan planı uygula",true);
        readonly Label planSummary=Style.Label("",14,true),planWarning=Style.Label("",13),energySummary=Style.Label("",13),status=Style.Label("",12),bioNote=Style.Label("",13),cultureHeading=Style.Label("",17,true);
        readonly Panel planFields=new Panel(),climateFields=new Panel(),cultureFields=new Panel();
        readonly DataGridView flows=Grid("Cihaz veya sistem","Adet","Güç / birim","Süre / gün","Elektrik / gün"),
            biology=Grid("Koşul","Senaryo","Başvuru aralığı","Uyum","Kaynak"),heatTable=Grid("Enerji kalemi","Sonuç");
        readonly Dictionary<string,NumericUpDown> targetControls=new Dictionary<string,NumericUpDown>();
        readonly Button cultureEdit=Style.Button("Bitki ayarları",true),applyRef=Style.Button("Referansı uygula"),compare=Style.Button("Türleri karşılaştır");
        string pathName;
        public StudioCase CurrentCase {get{return s;}}
        public StudioForm(){
            Text="HidroLab • Sera Stüdyosu";StartPosition=FormStartPosition.CenterScreen;try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
            AutoScaleMode=AutoScaleMode.None;BackColor=Style.Paper;Font=Style.Font(14);
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;MinimumSize=new Size(Math.Min(875,work.Width),Math.Min(615,work.Height));Size=new Size(Math.Min(1370,work.Width),Math.Min(885,work.Height));
            var root=Style.Table(1,5);Controls.Add(root);Style.Column(root,100);
            foreach(int h in new[]{51,60,98,-1,23})Style.Row(root,h);
            root.Controls.Add(Header(),0,0);root.Controls.Add(Selectors(),0,1);root.Controls.Add(Metrics(),0,2);
            tabs.Dock=DockStyle.Fill;tabs.Margin=new Padding(12,1,12,1);tabs.Font=Style.Font(14,true);tabs.SizeMode=TabSizeMode.Fixed;tabs.ItemSize=new Size(146,36);
            tabs.DrawMode=TabDrawMode.OwnerDrawFixed;tabs.DrawItem+=(o,e)=>{
                bool selected=tabs.SelectedIndex==e.Index;var box=e.Bounds;
                using(var brush=new SolidBrush(selected?forest:Color.FromArgb(228,236,228)))e.Graphics.FillRectangle(brush,box);
                TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,tabs.Font,box,selected?Color.White:Style.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                if(tabs.Focused&&selected)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(box,-4,-4),Color.White,forest);};
            foreach(var page in new[]{planPage,climatePage,devicePage,culturePage,harvestPage,bioPage,financePage,auditPage}){page.Padding=new Padding(8);page.BackColor=Color.White;page.Font=Style.Font(14);tabs.TabPages.Add(page);}
            tabs.SizeChanged+=(o,e)=>{
                int width=Math.Min(146,Math.Max(76,(tabs.ClientSize.Width-12)/tabs.TabCount));
                if(tabs.ItemSize.Width!=width)tabs.ItemSize=new Size(width,36);
            };
            tabs.AccessibleName="Çalışma alanları";tabs.SelectedTab=planPage;
            root.Controls.Add(tabs,0,3);status.Padding=new Padding(15,0,3,0);root.Controls.Add(status,0,4);
            BuildPlan();BuildEnergy();BuildDevices();BuildCulture();BuildAudit();BuildHarvest();BuildBiophysics();BuildFinance();BindAll();
            MarkSaved();
            FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing&&!ConfirmChanges())e.Cancel=true;};
            Disposed+=(o,e)=>harvestTips.Dispose();
        }
        static DataGridView Grid(params string[] headings){
            var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,
                BackgroundColor=Color.White,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,EnableHeadersVisualStyles=false,GridColor=Style.Line,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=33};
            g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(227,236,225);g.ColumnHeadersDefaultCellStyle.ForeColor=Style.Ink;
            g.ColumnHeadersDefaultCellStyle.Font=Style.Font(12,true);g.DefaultCellStyle.Font=Style.Font(13);g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(216,232,213);g.DefaultCellStyle.SelectionForeColor=Style.Ink;
            g.DefaultCellStyle.WrapMode=DataGridViewTriState.True;g.DefaultCellStyle.Padding=new Padding(4,2,3,2);g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(247,249,244);
            g.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;g.RowTemplate.MinimumHeight=27;
            foreach(var heading in headings){int i=g.Columns.Add(heading,heading);g.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;g.Columns[i].MinimumWidth=35;}
            return g;
        }
        static void Clear(Control host){foreach(Control c in host.Controls.Cast<Control>().ToArray())c.Dispose();}
        static TableLayoutPanel GridTable(params float[] cols){var t=Style.Table(cols.Length,1);foreach(var c in cols)Style.Column(t,c);return t;}
        static Label Title(string txt){var lab=Style.Label(txt,18,true);lab.Padding=new Padding(4,0,2,0);return lab;}
        static FlowLayoutPanel Bar(){return new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,Margin=Padding.Empty,Padding=Padding.Empty};}
        static Button Small(string name,int width,Action action=null){var b=Style.Button(name);b.Width=width;b.Height=30;b.Margin=new Padding(2);if(action!=null)b.Click+=(o,e)=>action();return b;}
        Control Header(){
            var t=Style.Table(7,1);t.BackColor=forest;t.Padding=new Padding(18,8,14,8);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));Style.Column(t,100);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,126));t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,116));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,74));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,112));t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,104));
            var logo=Style.Label("HidroLab",28,true);logo.ForeColor=Color.White;var name=Style.Label("Sera ve Mantar Stüdyosu",17);name.ForeColor=Color.FromArgb(218,235,214);
            name.SizeChanged+=(o,e)=>name.Text=name.Width<205?"Sera Stüdyosu":"Sera ve Mantar Stüdyosu";
            t.Controls.Add(logo,0,0);t.Controls.Add(name,1,0);
            Button cmpB=Style.Button("Senaryo kıyasla"),repB=Style.Button("Rapor (.html)"),fresh=Style.Button("Yeni"),open=Style.Button("Senaryo aç"),save=Style.Button("Kaydet",true);
            cmpB.Dock=repB.Dock=fresh.Dock=open.Dock=save.Dock=DockStyle.Fill;
            fresh.Click+=(o,e)=>NewScenario();fresh.AccessibleName="Yeni senaryo";
            harvestTips.SetToolTip(fresh,"Yeni senaryo (Ctrl+N)");harvestTips.SetToolTip(open,"Senaryo aç (Ctrl+O)");harvestTips.SetToolTip(save,"Senaryoyu kaydet (Ctrl+S)");
            cmpB.Click+=(o,e)=>CompareScenariosDialog();repB.Click+=(o,e)=>ExportHtmlReport();open.Click+=(o,e)=>Open();save.Click+=(o,e)=>Save();
            t.Controls.Add(cmpB,2,0);t.Controls.Add(repB,3,0);t.Controls.Add(fresh,4,0);t.Controls.Add(open,5,0);t.Controls.Add(save,6,0);return t;
        }
        Control Selectors(){
            var t=GridTable(12,22,19,20,13,14);t.Padding=new Padding(15,6,15,6);t.RowCount=2;Style.Row(t,24);Style.Row(t,-1);
            var boxes=new[]{mode,species,system,stage,cityBox,month};var names=new[]{"Üretim modu","Tür","Yetiştirme sistemi","Gelişim evresi","Konum (İl)","İklim ayı"};
            for(int i=0;i<boxes.Length;i++){var b=boxes[i];b.AccessibleName=names[i];b.Dock=DockStyle.Fill;b.Font=Style.Font(14);b.DropDownStyle=ComboBoxStyle.DropDownList;
                t.Controls.Add(Style.Label(names[i],12,true),i,0);t.Controls.Add(b,i,1);}
            mode.SelectedIndexChanged+=(o,e)=>{if(binding||mode.SelectedValue==null)return;s.Mushroom=(string)mode.SelectedValue=="fungus";BindAll();};
            species.SelectedIndexChanged+=(o,e)=>{if(binding||species.SelectedValue==null)return;if(s.Mushroom)BioCatalog.SelectSpecies(s,(string)species.SelectedValue);else s.Plant.Plant=(string)species.SelectedValue;BindAll();};
            system.SelectedIndexChanged+=(o,e)=>{if(binding||system.SelectedValue==null)return;if(s.Mushroom)s.Fungus.System=(string)system.SelectedValue;else s.Plant.System=(string)system.SelectedValue;BindAll();};
            stage.SelectedIndexChanged+=(o,e)=>{if(binding||!s.Mushroom||stage.SelectedValue==null)return;s.Fungus.Stage=(string)stage.SelectedValue;BindAll();};
            cityBox.SelectedIndexChanged+=(o,e)=>{if(binding||cityBox.SelectedValue==null)return;s.City=(string)cityBox.SelectedValue;RefreshAll();};
            month.SelectedIndexChanged+=(o,e)=>{if(binding||month.SelectedIndex<0)return;s.Month=month.SelectedIndex+1;RefreshAll();};return t;
        }
        static void Bind(ComboBox b,IEnumerable<KeyValuePair<string,string>> items,string selected){
            b.DisplayMember="Value";b.ValueMember="Key";b.DataSource=items.ToList();b.SelectedValue=selected;
        }
        static KeyValuePair<string,string> Pair(string k,string v){return new KeyValuePair<string,string>(k,v);}
        Control Metrics(){
            var t=Style.Table(1,2);Style.Row(t,-1);Style.Row(t,35);t.Padding=new Padding(12,0,12,2);
            var yields=GridTable(25,25,25,25);Style.Row(yields,-1);
            for(int i=0;i<cards.Length;i++)yields.Controls.Add(cards[i],i,0);
            t.Controls.Add(yields,0,0);t.Controls.Add(ElectricityStrip(),0,1);return t;
        }
        void BuildPlan(){
            var split=GridTable(63,37);planPage.Controls.Add(split);
            var left=Style.Table(1,5);Style.Row(left,40);Style.Row(left,-1);Style.Row(left,76);Style.Row(left,36);Style.Row(left,44);left.Padding=new Padding(0,0,8,0);
            var b=Bar();b.Controls.Add(Small("İzometrik",86,()=>scene.Preset(0)));b.Controls.Add(Small("Üstten",72,()=>scene.Preset(1)));b.Controls.Add(Small("Yan görünüm",114,()=>scene.Preset(2)));b.Controls.Add(Small("Görünümü sıfırla",135,()=>scene.Preset(0)));left.Controls.Add(b,0,0);
            scene.Dock=DockStyle.Fill;left.Controls.Add(scene,0,1);planSummary.Padding=planWarning.Padding=new Padding(5,0,3,0);left.Controls.Add(planSummary,0,2);
            var notice=Style.Table(2,1);Style.Column(notice,100);notice.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            notice.Controls.Add(planWarning,0,0);fitPlan.Width=160;fitPlan.Margin=new Padding(4,5,3,4);
            fitPlan.Click+=(o,e)=>{
                foreach(var pair in layout.FittedCounts(s))s.House[pair.Key]=pair.Value;
                BindAll();scene.Focus();
            };
            notice.Controls.Add(fitPlan,1,0);left.Controls.Add(notice,0,4);
            planCapital.Dock=DockStyle.Fill;planCapital.AccessibleName="Başlangıç yatırımı ve metraj";
            planCapital.Click+=(o,e)=>{tabs.SelectedTab=financePage;financePages.SelectedIndex=0;};left.Controls.Add(planCapital,0,3);
            var right=Style.Table(1,2);Style.Row(right,36);Style.Row(right,-1);right.Controls.Add(Title("Yerleşim ölçüleri"),0,0);planFields.Dock=DockStyle.Fill;right.Controls.Add(planFields,0,1);
            split.Controls.Add(left,0,0);split.Controls.Add(right,1,0);
        }
        void BuildEnergy(){
            var split=GridTable(59,41);climatePage.Controls.Add(split);
            var left=Style.Table(1,4);left.Padding=new Padding(0,0,10,0);Style.Row(left,31);left.RowStyles.Add(new RowStyle(SizeType.Percent,46));left.RowStyles.Add(new RowStyle(SizeType.Percent,54));Style.Row(left,62);
            var eBar=Style.Table(2,1);Style.Column(eBar,100);eBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            eBar.Controls.Add(Title("İç ve dış sıcaklık · gün profili"),0,0);
            var calBtn=Small("Saha Kalibrasyonu (CSV)",168,()=>ShowCalibrationDialog());eBar.Controls.Add(calBtn,1,0);
            left.Controls.Add(eBar,0,0);chart.Dock=DockStyle.Fill;left.Controls.Add(chart,0,1);left.Controls.Add(heatTable,0,2);energySummary.Padding=new Padding(4,1,3,0);left.Controls.Add(energySummary,0,3);
            var right=Style.Table(1,2);Style.Row(right,32);Style.Row(right,-1);right.Controls.Add(Title("İklim ve tesisat"),0,0);climateFields.Dock=DockStyle.Fill;right.Controls.Add(climateFields,0,1);
            split.Controls.Add(left,0,0);split.Controls.Add(right,1,0);heatTable.Columns[0].FillWeight=130;
        }
        void BuildDevices(){
            var t=Style.Table(1,4);Style.Row(t,35);Style.Row(t,41);Style.Row(t,-1);Style.Row(t,60);devicePage.Controls.Add(t);
            t.Controls.Add(Title("Cihazların elektrik tüketimi"),0,0);var b=Bar();
            b.Controls.Add(Small("Cihazı düzenle",130,()=>EditDevice(false)));b.Controls.Add(Small("Cihaz ekle",108,()=>EditDevice(true)));b.Controls.Add(Small("Cihazı kaldır",112,RemoveDevice));t.Controls.Add(b,0,1);
            flows.Columns[0].FillWeight=150;flows.Columns[1].FillWeight=48;flows.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0)EditDevice(false);};t.Controls.Add(flows,0,2);
            var note=Style.Label("Armatür adedi raf katı başınadır. Süre ürünün ışık programından gelir. Besin pompası, hava pompası ve nemlendirici seçilen sisteme göre devreye girer. NFT pompası için İklim ve enerji sekmesinde debiden güç hesabı da seçilebilir.",13);t.Controls.Add(note,0,3);
        }
        void BuildCulture(){
            var split=GridTable(62,38);culturePage.Controls.Add(split);var left=Style.Table(1,4);left.Padding=new Padding(0,0,7,0);
            Style.Row(left,36);Style.Row(left,42);Style.Row(left,-1);Style.Row(left,88);left.Controls.Add(cultureHeading,0,0);
            var buttons=Bar();foreach(var x in new[]{cultureEdit,applyRef,compare}){x.Height=32;x.Width=x==applyRef?152:x==compare?152:134;x.Margin=new Padding(2,3,4,3);buttons.Controls.Add(x);}
            cultureEdit.Click+=(o,e)=>EditPlant();applyRef.Click+=(o,e)=>ApplyReference();compare.Click+=(o,e)=>CompareSpecies();
            left.Controls.Add(buttons,0,1);biology.Columns[0].FillWeight=95;biology.Columns[1].FillWeight=75;biology.Columns[2].FillWeight=110;biology.Columns[3].FillWeight=62;biology.Columns[4].FillWeight=138;
            biology.AccessibleName="Girilen ayarların kaynak aralıklarıyla karşılaştırması";
            biology.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==4)OpenLink(biology.Rows[e.RowIndex].Tag as string);};
            left.Controls.Add(biology,0,2);left.Controls.Add(bioNote,0,3);
            var right=Style.Table(1,2);Style.Row(right,31);Style.Row(right,-1);right.Controls.Add(Title("Senaryo girdileri"),0,0);cultureFields.Dock=DockStyle.Fill;right.Controls.Add(cultureFields,0,1);split.Controls.Add(left,0,0);split.Controls.Add(right,1,0);
        }
        void BuildAudit(){
            var text=new RichTextBox{Dock=DockStyle.Fill,BackColor=Color.White,BorderStyle=BorderStyle.None,ReadOnly=true,Font=Style.Font(15),DetectUrls=true,ScrollBars=RichTextBoxScrollBars.Vertical};
            string mTxt="",kTxt="";using(var ms=Model.Resource("METHODS.md"))if(ms!=null)using(var mr=new StreamReader(ms))mTxt=mr.ReadToEnd();using(var ks=Model.Resource("Karsilastirma.txt"))if(ks!=null)using(var kr=new StreamReader(ks))kTxt=kr.ReadToEnd();text.Text="HidroLab · AGPL-3.0-only\nKaynak: https://github.com/modern-khan/HidroLab\nLisans: https://www.gnu.org/licenses/agpl-3.0.html\n\n"+mTxt+"\n\n========================================\nSÜRÜM KARŞILAŞTIRMA RAPORU\n========================================\n\n"+kTxt;
            using(var head=Style.Font(16,true)){
                int pos=0;foreach(string line in text.Lines){if((line.Length>1&&char.IsDigit(line[0])&&line.Take(3).Contains('.'))||pos==0||line=="Modelin dayanakları ve sınırları"){
                    text.Select(pos,line.Length);text.SelectionColor=forest;text.SelectionFont=head;}pos+=line.Length+1;}
            }
            text.Select(0,0);text.ScrollToCaret();text.LinkClicked+=(o,e)=>OpenLink(e.LinkText);
            var page=Style.Table(1,2);Style.Row(page,38);Style.Row(page,-1);
            var tools=Bar();tools.Controls.Add(Small("Veri kataloğu",140,ShowCatalog));tools.Controls.Add(Small("Model kartı",120,ShowModelCard));
            tools.Controls.Add(Style.Label("Model "+Catalog.Data.modelVersion+"   ·   Veri "+Catalog.Data.dataVersion,13,true));
            page.Controls.Add(tools,0,0);page.Controls.Add(text,0,1);auditPage.Controls.Add(page);
        }
        void OpenLink(string url){
            Uri u;if(!Uri.TryCreate(url,UriKind.Absolute,out u)||u.Scheme!="https")return;
            try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception){MessageBox.Show(this,u.AbsoluteUri,"Kaynak adresi");}
        }
        sealed class InputPane {
            readonly TableLayoutPanel table;
            public InputPane(Panel parent){
                Clear(parent);var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};parent.Controls.Add(scroll);
                table=new TableLayoutPanel{ColumnCount=2,RowCount=0,Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(3,0,7,5)};
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));scroll.Controls.Add(table);
            }
            void Add(Control label,Control input,int height){
                int i=table.RowCount++;table.RowStyles.Add(new RowStyle(SizeType.Absolute,height));table.Controls.Add(label,0,i);
                if(input==null)table.SetColumnSpan(label,2);else table.Controls.Add(input,1,i);
            }
            public void Group(string txt){var l=Style.Label(txt,13,true);l.BackColor=Color.FromArgb(229,237,224);l.Padding=new Padding(8,2,0,2);Add(l,null,31);}
            public void Field(string name,Control editor){Add(Style.Label(name,13),editor,35);}
            public void Wide(Control c,int height){Add(c,null,height);}
            public void Note(string txt,int height){var l=Style.Label(txt,13);l.Padding=new Padding(4,1,3,1);Add(l,null,height);}
            public NumericUpDown Number(Input i,double v,Action<double> changed){
                var box=Numeric(i,v);box.Dock=DockStyle.Fill;box.Margin=new Padding(2,4,1,2);box.ValueChanged+=(o,e)=>changed((double)box.Value);
                var l=Style.Label(i.Name+(i.Unit.Length>0?"  ("+i.Unit+")":""),13);Add(l,box,38);return box;
            }
            public void Choice(string name,IEnumerable<KeyValuePair<string,string>> items,string selected,Action<string> changed){
                var b=Style.Select(items,selected);b.AccessibleName=name;b.Font=Style.Font(12);b.Margin=new Padding(1,5,1,1);
                b.DropDownWidth=Math.Max(225,items.Select(x=>TextRenderer.MeasureText(x.Value,b.Font).Width+32).DefaultIfEmpty().Max());
                b.SelectionChangeCommitted+=(o,e)=>changed((string)b.SelectedValue);Add(Style.Label(name,13),b,38);
            }
        }
        static NumericUpDown Numeric(Input i,double value){
            int decimals=0;foreach(double raw in new[]{i.Step,i.Min,value}){decimal scaled=(decimal)raw;int n=0;while(n<3&&scaled!=decimal.Truncate(scaled)){n++;scaled*=10;}decimals=Math.Max(decimals,n);}
            return new NumericUpDown{AccessibleName=i.Name,Font=Style.Font(14),Minimum=(decimal)i.Min,Maximum=(decimal)i.Max,Increment=(decimal)i.Step,DecimalPlaces=decimals,Value=(decimal)value,TextAlign=HorizontalAlignment.Right};
        }
        void BindAll(){
            binding=true;
            try{
                Bind(mode,new[]{Pair("plant","Bitki"),Pair("fungus","Mantar")},s.Mushroom?"fungus":"plant");
                var list=s.Mushroom?Mycology.Profiles.Select(x=>Pair(x.Key,x.Value.Name)):Model.Data.plants.Select(x=>Pair(x.Key,x.Value.name));
                Bind(species,list.OrderBy(x=>x.Value,StringComparer.Create(Model.Culture,false)),s.Mushroom?s.Fungus.Species:s.Plant.Plant);
                Bind(system,s.Mushroom?Mycology.Systems:Model.Data.systems,s.Mushroom?s.Fungus.System:s.Plant.System);
                if(s.Mushroom)Bind(stage,Mycology.Stages,s.Fungus.Stage);else Bind(stage,new[]{Pair("crop",Model.Data.plants[s.Plant.Plant].stage)},"crop");stage.Enabled=s.Mushroom;
                Bind(cityBox,ClimateCatalog.Cities.Select(x=>Pair(x.Key,x.Value.Name)),s.City);
                if(month.Items.Count==0)month.Items.AddRange(Ankara.Months);month.SelectedIndex=s.Month-1;targetControls.Clear();
                var plan=new InputPane(planFields);foreach(var i in Settings.Geometry){
                    if(i.Key=="width")plan.Group("Sera kabuğu");if(i.Key=="rows")plan.Group("Raf planı ve geçişler");if(i.Key=="tiers")plan.Group("Kat ve ürün aralıkları");
                    plan.Number(i,s.House[i.Key],v=>{s.House[i.Key]=v;RefreshAll();});
                }
                var live=s.Mushroom?s.Fungus.Values:s.Plant.Values;
                if(s.Mushroom&&s.ModelRevision==8){
                    var local=s.Harvest.For(s);
                    if(local.RecordedDry.HasValue){live["dryWeight"]=local.RecordedDry.Value;live["freshYield"]=local.RecordedFresh.Value;}
                }
                var distance=Catalog.InputFor(s.Mushroom?"fungus":"plantInput","distance","Armatür–ürün aralığı");
                targetControls["planDistance"]=plan.Number(distance,live["distance"],v=>{live["distance"]=v;LinkedRefresh();});
                plan.Note("Her hat ve her ürün için merkez aralığının yarısı iki uçta ayrılır. Raflar saçak kotunun altında kalır.",58);
                var climate=new InputPane(climateFields);climate.Group("Termostat ve başlangıç");
                var temp=Catalog.InputFor(s.Mushroom?"fungus":"plantInput","air","Hedef iç sıcaklık");
                targetControls["climate"]=climate.Number(temp,s.Target(),v=>{live["air"]=v;LinkedRefresh();});
                foreach(var i in Settings.Climate){
                    if((i.Key=="pumpHead"||i.Key=="pumpEfficiency") && (s.Mushroom||s.Plant.System!="nft"))continue;
                    if(i.Key=="u"){
                        climate.Group("Örtü ve ısı kayıpları");
                        climate.Choice("Örtü değeri yükle",new[]{Pair("pick","Örtü seç…"),Pair("6.2","Tek plastik"),Pair("4","Çift PE"),Pair("2.8","IR çift PE")},
                            "pick",v=>{if(v!="pick"){s.House["u"]=double.Parse(v,System.Globalization.CultureInfo.InvariantCulture);BindAll();}});
                    }
                    if(i.Key=="heat")climate.Group("İklimlendirme ve havalandırma");
                    if(i.Key=="pumpHead"){
                        climate.Group("NFT pompa hesabı");
                        climate.Choice("Güç yöntemi",new[]{Pair("meter","Priz gücü"),Pair("flow","Debi ve basma yüksekliği")},s.PumpHydraulic?"flow":"meter",v=>{s.PumpHydraulic=v=="flow";RefreshAll();});
                    }
                    climate.Number(i,s.House[i.Key],v=>{s.House[i.Key]=v;RefreshAll();});
                }
                var culture=new InputPane(cultureFields);cultureEdit.Visible=!s.Mushroom;
                if(s.Mushroom){
                    culture.Group("Ortam ve ışık");
                    culture.Choice("Armatür türü",Mycology.Lamps,s.Fungus.Lamp,v=>{s.Fungus.Lamp=v;RefreshAll();});
                    foreach(var i in Settings.Fungi){
                        if(s.ModelRevision==8&&(i.Key=="dryWeight"||i.Key=="freshYield"))continue;
                        if(i.Key=="subMoisture"){
                            culture.Group("Yetiştirme ortamı");
                            var substrates=Mycology.Substrates.Select(z=>Pair(z.Key,z.Value+(s.ModelRevision==8&&BioCatalog.Trials(s.Fungus.Species,z.Key).Count>0?" · deney var":"")));
                            culture.Choice("Substrat türü",substrates,s.Fungus.Substrate,v=>{s.Fungus.Substrate=v;BindAll();});
                            if(s.ModelRevision==8)foreach(var study in BioCatalog.Trials(s.Fungus).Where(x=>x.Recipe!=null)){
                                var recipe=study.Recipe;
                                var apply=Small("Reçeteyi uygula · "+study.RecipeName,215,()=>{live["recipeBase"]=recipe[0];live["recipeBran"]=recipe[1];live["recipeMin"]=recipe[2];BindAll();});
                                apply.AccessibleName="Deney reçetesini uygula · "+study.RecipeName;apply.Dock=DockStyle.Fill;
                                culture.Wide(apply,35);
                            }
                        }
                        if(i.Key=="dryWeight")culture.Group("Parti ve hasat");
                        if(i.Key=="batchKg"){culture.Group("Kuru karışım hesabı");BatchInputs(culture,"cultureBatch");continue;}
                        var box=culture.Number(i,live[i.Key],v=>{
                            live[i.Key]=v;
                            if(s.ModelRevision==8&&i.Key.StartsWith("recipe"))BindHarvest();
                            LinkedRefresh();
                        });if(i.Key=="air"||i.Key=="distance")targetControls["bio"+i.Key]=box;
                    }
                }else{
                    culture.Group("Ortam ve ışık");foreach(var k in new[]{"air","humidity","water","ph","ec","hours","distance"}){
                        var f=Model.Field(k);var i=new Input(k,(string)f[0],(string)f[1],Model.Number(f[2]),Model.Number(f[3]),Model.Number(f[4]),live[k]);
                        var box=culture.Number(i,live[k],v=>{live[k]=v;LinkedRefresh();});if(k=="air"||k=="distance")targetControls["bio"+k]=box;
                    }
                    culture.Note("Mineralleri, gübreleri, ışık kaynağını ve PPFD ölçümünü değiştirmek için Bitki ayarları’nı açın.",72);
                }
                BindHarvest();
            }finally{binding=false;}
            RefreshAll();
        }
        void LinkedRefresh(){
            if(binding)return;binding=true;
            try{foreach(var p in targetControls){double v=p.Key.EndsWith("Batch")?s.Fungus.Values["batchKg"]:p.Key.EndsWith("istance")?(s.Mushroom?s.Fungus.Values["distance"]:s.Plant.Values["distance"]):s.Target();
                if(p.Value.Value!=(decimal)v)p.Value.Value=(decimal)v;}}
            finally{binding=false;}RefreshAll();
        }
        string LineName(){return s.Mushroom?"blok sırası":s.Plant.System=="nft"?"su kanalı":s.Plant.System=="dwc"?"sal sırası":"damlama hattı";}
        static string Kwh(double x){return x.ToString("N2",Model.Culture)+" kWh";}
        void RefreshAll(){
            if(binding)return;latestRisk=null;electricity=null;layout=LayoutResult.Solve(s);energy=Energy.Run(s,layout);crop=s.Mushroom?null:Model.Evaluate(s.Plant);
            bool err=!s.Mushroom&&crop.Error!=null;fit=err?null:DayFit.EvaluateYear(s,layout,energy);
            if(energy.BioYear!=null)electricity=energy.BioYear.Electricity;
            scene.ShowScene(s,layout);chart.Set(energy,s.Target());
            double requested=s.House["rows"]*s.House["bays"];
            planSummary.Text=layout.Racks+" raf × "+layout.Tiers+" kat   ·   "+layout.Lines+" "+LineName()+"   ·   "+layout.Sites.ToString("N0",Model.Culture)+" yer   ·   "+Model.F(layout.TotalLength)+" m hat\n"+
                Model.F(layout.Area)+" m² taban   ·   "+Model.F(layout.Surface)+" m² raf yüzeyi   ·   "+Model.F(layout.Volume)+" m³ iç hacim";
            if(!s.Mushroom&&s.Plant.System=="nft")planSummary.Text+="\nToplam debi "+Model.F(Energy.FlowRequired(s,layout))+" L/dk   ·   pompa tahmini "+Model.F(Energy.PumpWatts(s,layout))+" W   ·   tüketim hesabı "+(s.PumpHydraulic?"debiden":"priz gücünden");
            var changes=layout.FittedCounts(s);
            fitPlan.Visible=changes.Count>0;
            var labels=new Dictionary<string,string>{{"rows","Enine sıra"},{"bays","Boyuna modül"},{"tiers","Kat"},{"lanes","Hat"}};
            harvestTips.SetToolTip(fitPlan,string.Join("\n",changes.Select(p=>labels[p.Key]+"   "+Model.F(s.House[p.Key])+" → "+p.Value)));
            string capacity=layout.Racks<requested?Model.F(requested)+" raf istendi, "+layout.Racks+" raf sığıyor. ":"";
            planWarning.Text=layout.Notes.Count==0?"Raflar, geçişler ve ürün aralıkları seraya sığıyor.":capacity+string.Join(" ",layout.Notes);
            planWarning.BackColor=layout.Notes.Count==0?Color.White:Color.FromArgb(255,245,223);
            harvestTips.SetToolTip(planWarning,planWarning.Text);
            planWarning.ForeColor=layout.Notes.Count==0?Style.Green:Color.FromArgb(146,87,35);
            string reach=energy.ReachHour<0?"İlk 24 saatte ulaşılamadı":Model.F(energy.ReachHour)+" sa  ·  "+Kwh(energy.ToReach)+" iklimlendirme elektriği";
            heatTable.Rows.Clear();
            heatTable.Rows.Add("Hedefe ilk erişim",reach);heatTable.Rows.Add("Isıtma",Kwh(energy.Heat)+" ısıl  /  "+Kwh(energy.HeatElectric)+" elektrik");
            heatTable.Rows.Add("Soğutma",Kwh(energy.Cool)+" ısıl  /  "+Kwh(energy.CoolElectric)+" elektrik");
            heatTable.Rows.Add("Diğer cihazlar",Kwh(energy.DeviceElectric));heatTable.Rows.Add("Toplam elektrik • gösterilen gün",Kwh(energy.Total));
            heatTable.Rows.Add("Toplam elektrik • "+Ankara.Months[s.Month-1],Kwh(energy.Monthly)+"  /  "+(s.ModelRevision==8?energy.OperatingDays:Ankara.Days[s.Month-1])+" açık gün");
            string uDesc="U ±%"+Model.F(s.House["uUncertainty"])+", ±"+Model.F(s.House["tempUncertainty"])+" °C"+(s.Mushroom?", solunum ±%"+Model.F(Mycology.Profiles[s.Fungus.Species].RespUncertaintyPct):"");heatTable.Rows.Add("Aylık elektrik duyarlılık bandı ("+uDesc+")",Kwh(energy.MonthlyLow)+" – "+Kwh(energy.MonthlyHigh));
            if(!s.Mushroom)heatTable.Rows.Add("Bitki terleme & VPD (günlük)",Model.F(energy.TranspirationLitersPerDay)+" L/gün  ·  "+Kwh(energy.LatentCool)+" gizli ısı  ·  VPD "+Model.F(energy.IndoorVpdKpa)+" kPa");
            else heatTable.Rows.Add("Mantar solunum ısısı ve CO₂",Kwh(energy.MetabolicHeat)+" ısıl · "+Model.F(energy.MetabolicCo2GramsPerHour)+" g CO₂/sa");
            heatTable.Rows.Add("Hedefi korumak için tepe güç",Model.F(energy.PeakRequiredHeat)+" kW ısıtma  /  "+Model.F(energy.PeakRequiredCool)+" kW soğutma");
            heatTable.Rows.Add("24 saat hedefi korumak için ısıl enerji",Kwh(energy.HoldHeat)+" ısıtma  /  "+Kwh(energy.HoldCool)+" soğutma");
            heatTable.Rows.Add("Başlangıçtan hedefe ısıl kütle farkı",Kwh(Math.Abs(energy.StoredDifference))+(energy.StoredDifference<0?" uzaklaştırılacak":" depolanacak"));
            int m=s.Month-1;var cty=ClimateCatalog.For(s.City);energySummary.Text=cty.Name+" ("+cty.Source+") • ortalama "+Model.F(cty.Mean[m])+" °C   ·   ışınım "+Model.F(cty.Radiation[m]/3.6)+" kWh/m²/gün   ·   öğle "+Ankara.Clock(cty.SolarNoon(m))+"\n"+
                "İç sıcaklık "+Model.F(energy.MinIndoor)+" – "+Model.F(energy.MaxIndoor)+" °C   ·   hedef ±0,5 °C dışında "+Model.F(energy.HoursOff)+" saat";
            int old=flows.CurrentRow==null?-1:flows.CurrentRow.Index;flows.Rows.Clear();
            foreach(var x in energy.Loads)flows.Rows.Add(x.Device.Name,x.Units,Model.F(x.UnitWatts)+" W",Model.F(x.Hours)+" sa",Kwh(x.Kwh));
            if(energy.BioYear!=null&&!energy.BioYear.Selected.Operating){
                chart.Set(null,s.Target());heatTable.Rows.Clear();heatTable.Rows.Add("İşletme takvimi","Bu ay kapalı");
                heatTable.Rows.Add("Elektrik","0 kWh");energySummary.Text="Bu ayda işletme günü yok. Takvimi Hasat planı bölümünde değiştirebilirsiniz.";
            }
            if(old>=0 && old<flows.Rows.Count)flows.CurrentCell=flows.Rows[old].Cells[0];
            RefreshProduction();
            if(s.Mushroom)planSummary.Text+="\n"+MushroomBatchText(production);
            harvestTips.SetToolTip(planSummary,planSummary.Text);UpdateTitle();
            RefreshBio();RefreshFinance();UpdateBiology(err);status.Text=cty.Name+"  •  "+Ankara.Months[m]+" temsilî günü      |      "+(pathName==null?"Çalışma senaryosu":Path.GetFileName(pathName))+"      |      "+cty.TempSource;
            if(energy.BioYear!=null){var selected=energy.BioYear.Selected;status.Text=cty.Name+"   ·   "+selected.Date.ToString("dd MMMM yyyy",Model.Culture)+"   ·   "+selected.Stage+"   ·   Model 8";}
        }
        void UpdateBiology(bool error){
            biology.Rows.Clear();
            if(s.Mushroom){
                var f=s.Fungus;var profile=Mycology.Profiles[f.Species];var b=f.Bands(s.ModelRevision);var v=f.Values;
                cultureHeading.Text="Ayar uyumu "+f.Score(s.ModelRevision)+" / 100   ·   "+profile.Name+"   ·   "+profile.Latin;
                foreach(var band in b){
                    var field=Settings.Fungi.First(x=>x.Key==band.Key);var src=Mycology.Sources[band.Source];bool ok=band.Meets(f.Effective(band.Key));
                    string note=band.ReferenceOnly?"Deney ayarı":ok?"Aralıkta":band.Ceiling||f.Effective(band.Key)>band.High?"Yüksek":"Düşük";
                    int row=biology.Rows.Add(field.Name,Model.F(f.Effective(band.Key))+" "+field.Unit,band.Display+" "+field.Unit,note,src[0]);biology.Rows[row].Tag=src[1];
                    if(!ok&&!band.ReferenceOnly){
                        var style=biology.Rows[row].Cells[3].Style;
                        style.BackColor=style.SelectionBackColor=Color.FromArgb(255,240,215);
                        style.ForeColor=style.SelectionForeColor=Color.FromArgb(130,68,18);
                    }
                }
                double basePct=v["recipeBase"],bran=v["recipeBran"],min=v["recipeMin"],batch=production.DryKg;
                string recipe=Math.Abs(basePct+bran+min-100)>.01?"Karışım paylarının toplamı %100 olmalı.":"Kuru karışım  "+Model.F(batch*basePct/100)+" kg baz + "+Model.F(batch*bran/100)+" kg kepek + "+Model.F(batch*min/100)+" kg mineral.";
                var scored=b.Where(x=>!x.ReferenceOnly).ToList();
                bioNote.Text="Seçili evrede "+scored.Count(x=>x.Meets(f.Effective(x.Key)))+" / "+scored.Count+" ayar aralıkta. Yıllık simülasyonu üstteki uyum kartından inceleyin.\n"+(s.ModelRevision==8?FungusYieldBasis(s):"Girilen parti BE %"+Model.F(f.BiologicalEfficiency()))+"\n"+recipe+"\n"+(s.ModelRevision==8?BioCatalog.Room(f).Note:profile.Note);
            }else{
                var p=Model.Data.plants[s.Plant.Plant];cultureHeading.Text=p.name+"   ·   "+p.latin;
                if(error){bioNote.Text=crop.Error;return;}
                cultureHeading.Text="Ayar uyumu "+crop.Total+" / 100   ·   "+p.name+"   ·   "+p.latin;
                foreach(var x in crop.Items){var source=Model.Data.sources[x.Source];int n=biology.Rows.Add(x.Name,Model.F(x.Value)+" "+x.Unit,x.Target,Style.Pct(x.Score)+" / 100",source[0]);biology.Rows[n].Tag=source[1];}
                bioNote.Text=(energy.BioYear!=null&&!energy.BioYear.Selected.Operating?"Seçili ayda işletme kapalı.":"Gösterilen günde türe uygun sıcaklıkta "+Model.F(fit.AirHours)+" sa.")+" Yıllık simülasyonu üstteki uyum kartından inceleyin.\n"+p.dliNote+"   •   Kaynağı açmak için hücreye çift tıklayın.";
            }
            harvestTips.SetToolTip(bioNote,bioNote.Text);
        }
        void EditPlant(){using(var d=new MainForm(s.Plant)){d.StartPosition=FormStartPosition.CenterParent;d.ShowDialog(this);s.Plant=d.ActiveScenario;}BindAll();}
        void ApplyReference(){
            if(s.Mushroom){var f=s.Fungus;var bands=f.Bands(s.ModelRevision);foreach(var b in bands)f.Values[b.Key]=b.Reference(f.Values[b.Key]);
                if(bands.Any(x=>x.Key=="lux"||x.Key=="hours"&&x.High>0)){if(f.Lamp=="dark")f.Lamp="led5000";if(f.Values["hours"]==0)f.Values["hours"]=12;}}
            else{
                var p=Model.Data.plants[s.Plant.Plant];var v=s.Plant.Values;
                foreach(string k in new[]{"ph","ec","water","air","humidity"}.Concat(Model.Minerals)){var range=p.Range(k);if(range!=null)v[k]=(range[0]+range[1])/2;}
                foreach(string k in Model.Data.salts.Keys)v[k]=0;
                v["oxygen"]=s.Plant.System=="nft"&&p.oxygen!=null?p.oxygen.Average():7;v["alk"]=80;v["flow"]=1.2;v["drain"]=18;v["solar"]=0;s.Plant.LightMode="sensor";if(v["hours"]==0)v["hours"]=16;
                double desired=(p.dli[0]+p.dli[1])/2;v["hours"]=Math.Max(v["hours"],Math.Ceiling(desired/(5000*.0036)));v["ppfd"]=desired/(.0036*v["hours"]);
            }BindAll();
        }
        void CompareSpecies(){
            using(var d=new Form{Text="Aynı koşullarda tür karşılaştırması",Size=new Size(730,550),StartPosition=FormStartPosition.CenterParent,Font=Font}){
                var grid=Grid("Tür","Bilimsel ad","Uyum puanı (0–100)","Değerlendirilen koşul","Kanıt düzeyi");d.Controls.Add(grid);
                if(s.Mushroom){
                    var f=s.Fungus;string original=f.Species;
                    try{var scores=new List<Tuple<MushroomProfile,int,int,string>>();foreach(var x in Mycology.Profiles){f.Species=x.Key;scores.Add(Tuple.Create(x.Value,f.Score(s.ModelRevision),f.Bands(s.ModelRevision).Count(v=>!v.ReferenceOnly),EvidenceLabel(s)));}
                        foreach(var x in scores.OrderByDescending(z=>z.Item2))grid.Rows.Add(x.Item1.Name,x.Item1.Latin,x.Item2+" / 100",x.Item3,x.Item4);}
                    finally{f.Species=original;}
                }else foreach(var x in Model.Data.plants.Select(z=>new{P=z.Value,R=Model.Evaluate(s.Plant,z.Key),Evidence=BioCatalog.Data.Plants[z.Key].Evidence}).OrderByDescending(z=>z.R.Total))grid.Rows.Add(x.P.name,x.P.latin,x.R.Error==null?x.R.Total+" / 100":"Ölçüm geçersiz",x.R.Items.Count,x.Evidence);
                d.ShowDialog(this);
            }
        }
        void EditDevice(bool add){
            int ix=flows.CurrentRow==null?-1:flows.CurrentRow.Index;if(!add&&(ix<0||ix>=s.Devices.Count))return;if(add&&s.Devices.Count>=80)return;
            var original=add?new Device("other","Ek cihaz",1,100,8,8,0):s.Devices[ix];
            using(var d=new DeviceForm(original,s.Mushroom?s.Fungus.Values["hours"]:s.Plant.Values["hours"])){
                if(d.ShowDialog(this)!=DialogResult.OK)return;if(add)s.Devices.Add(d.Value);else s.Devices[ix]=d.Value;
            }RefreshAll();
        }
        void RemoveDevice(){if(flows.CurrentRow==null)return;int ix=flows.CurrentRow.Index;
            if(MessageBox.Show(this,s.Devices[ix].Name+" senaryodan kaldırılsın mı?","Cihazı kaldır",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            s.Devices.RemoveAt(ix);RefreshAll();}
        sealed class DeviceForm:Form{
            public Device Value;
            public DeviceForm(Device d,double lampHours){
                Text="Cihaz ayarları";Size=new Size(485,430);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;Font=Style.Font(14);
                var t=Style.Table(2,9);Style.Column(t,55);Style.Column(t,45);t.Padding=new Padding(12);Controls.Add(t);
                for(int i=0;i<8;i++)Style.Row(t,39);Style.Row(t,-1);var name=new TextBox{Dock=DockStyle.Fill,Text=d.Name,MaxLength=100};t.Controls.Add(Style.Label("Cihaz adı",14),0,0);t.Controls.Add(name,1,0);
                var role=Style.Select(Device.Roles,d.Role);t.Controls.Add(Style.Label("Cihaz işlevi",14),0,1);t.Controls.Add(role,1,1);
                var specs=Catalog.Inputs("deviceInput");double[] current={d.Count,d.Watts,d.Hours,d.Start,d.HeatPercent};
                var boxes=new List<NumericUpDown>();for(int j=0;j<specs.Length;j++){var i=specs[j];var n=Numeric(i,current[j]);n.Dock=DockStyle.Top;boxes.Add(n);
                    t.Controls.Add(Style.Label(i.Name+"  "+i.Unit,14),0,j+2);t.Controls.Add(n,1,j+2);}
                var hint=Style.Label("",12);t.Controls.Add(hint,0,7);t.SetColumnSpan(hint,2);
                Action showRole=()=>{bool lamp=(string)role.SelectedValue=="lamp";boxes[2].Enabled=!lamp;t.GetControlFromPosition(0,2).Text=lamp?"Raf katı başına adet":"Cihaz adedi";
                    hint.Text=lamp?"Süre, seçili ürünün ışık programından gelir.":"";if(lamp)boxes[2].Value=(decimal)lampHours;};
                role.SelectionChangeCommitted+=(o,e)=>showRole();showRole();
                var ok=Style.Button("Uygula",true);var cancel=Style.Button("Vazgeç");cancel.DialogResult=DialogResult.Cancel;t.Controls.Add(cancel,0,8);t.Controls.Add(ok,1,8);AcceptButton=ok;CancelButton=cancel;
                ok.Click+=(o,e)=>{if(string.IsNullOrWhiteSpace(name.Text)){name.Focus();return;}Value=new Device((string)role.SelectedValue,name.Text.Trim(),(int)boxes[0].Value,(double)boxes[1].Value,(double)boxes[2].Value,(double)boxes[3].Value,(double)boxes[4].Value);DialogResult=DialogResult.OK;};
            }
        }

        void CompareScenariosDialog(){
            using(var ofd=new OpenFileDialog{Title="Karşılaştırılacak senaryoyu seçin",Filter="Sera Stüdyosu (*.sera)|*.sera|Eski biçimler (*.hidro;*.json)|*.hidro;*.json"}){
                if(ofd.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    var s2=StudioCase.Load(ofd.FileName);
                    var lay2=LayoutResult.Solve(s2);var en2=Energy.Run(s2,lay2);
                    var fit2=DayFit.EvaluateYear(s2,lay2,en2);var hr2=en2.BioYear!=null?en2.BioYear.Harvest:Harvest.Estimate(s2,lay2,fit2);
                    using(var d=new Form{Text="Senaryo Karşılaştırma • Mevcut vs. "+Path.GetFileName(ofd.FileName),Font=Style.Font(13),Size=new Size(780,480),StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,Padding=new Padding(12)}){
                        var g=Grid("Ölçüt","Mevcut Senaryo","Karşılaştırılan Senaryo","Fark (Δ)");
                        string n1=s.Mushroom?Mycology.Profiles[s.Fungus.Species].Name:Model.Data.plants[s.Plant.Plant].name;
                        string n2=s2.Mushroom?Mycology.Profiles[s2.Fungus.Species].Name:Model.Data.plants[s2.Plant.Plant].name;
                        g.Rows.Add("Konum / Ay",ClimateCatalog.For(s.City).Name+" · "+Ankara.Months[s.Month-1],ClimateCatalog.For(s2.City).Name+" · "+Ankara.Months[s2.Month-1],"—");
                        g.Rows.Add("Mod / Tür",(s.Mushroom?"Mantar":"Bitki")+" · "+n1,(s2.Mushroom?"Mantar":"Bitki")+" · "+n2,"—");
                        g.Rows.Add("Fiziksel raf yeri",layout.Sites.ToString("N0",Model.Culture),lay2.Sites.ToString("N0",Model.Culture),(lay2.Sites-layout.Sites).ToString("+#,##0;-#,##0;0",Model.Culture));
                        g.Rows.Add("Partide dolu yer",production.Planted.ToString("N0",Model.Culture),hr2.Planted.ToString("N0",Model.Culture),(hr2.Planted-production.Planted).ToString("+#,##0;-#,##0;0",Model.Culture));
                        if(s.Mushroom&&s2.Mushroom)g.Rows.Add("Parti kuru substratı (kg)",Model.F(production.DryKg),Model.F(hr2.DryKg),Model.F(hr2.DryKg-production.DryKg));
                        bool comparable=fit!=null&&fit2!=null&&layout.Sites>0&&lay2.Sites>0;
                        g.Rows.Add("Yıllık uyum · simülasyon",AnnualFitText(layout,fit),AnnualFitText(lay2,fit2),comparable?(fit2.AnnualMeanScore-fit.AnnualMeanScore).ToString("+0;-0;0"):"—");
                        bool yieldComparable=!production.YieldMissing&&!hr2.YieldMissing;
                        g.Rows.Add("Sezonluk verim",production.YieldText(production.Season.Low,production.Season.High),hr2.YieldText(hr2.Season.Low,hr2.Season.High),yieldComparable?Model.F(hr2.Season.High-production.Season.High)+" kg (üst)":"—");
                        g.Rows.Add("Yıllık toplam verim",production.YieldText(production.Year.Low,production.Year.High),hr2.YieldText(hr2.Year.Low,hr2.Year.High),yieldComparable?Model.F(hr2.Year.High-production.Year.High)+" kg (üst)":"—");
                        g.Rows.Add("Yıllık hasat turu",production.YieldMissing?"—":production.Year.Events.Count+" tur",hr2.YieldMissing?"—":hr2.Year.Events.Count+" tur",yieldComparable?(hr2.Year.Events.Count-production.Year.Events.Count).ToString("+0;-0;0"):"—");
                        var budget2=en2.BioYear==null?ElectricityCalendar.Calculate(s2,lay2):en2.BioYear.Electricity;
                        AddElectricComparison(g,"Açık gün başına elektrik",electricity.AverageOperatingDay,budget2.AverageOperatingDay);
                        AddElectricComparison(g,"Sezonluk elektrik",electricity.Season.Total,budget2.Season.Total);
                        AddElectricComparison(g,"Yıllık elektrik",electricity.Year.Total,budget2.Year.Total);
                        g.Rows.Add("Aylık elektrik",Kwh(energy.Monthly),Kwh(en2.Monthly),Model.F(en2.Monthly-energy.Monthly)+" kWh");
                        d.Controls.Add(g);if(s.ModelRevision==8&&s2.ModelRevision==8){var drill=Small("Ekonomik etkiler · tornado",210,()=>ShowTornado(s2));drill.Dock=DockStyle.Bottom;d.Controls.Add(drill);}d.ShowDialog(this);
                    }
                }catch(Exception ex){status.Text="Karşılaştırma yüklenemedi: "+ex.Message;}
            }
        }
        void ExportHtmlReport(){
            using(var sfd=new SaveFileDialog{Filter="HTML Raporu (Yazdır/PDF) (*.html)|*.html",FileName="HidroLab_Rapor_"+DateTime.Today.ToString("yyyyMMdd")+".html"}){
                if(sfd.ShowDialog(this)!=DialogResult.OK)return;
                string spName=s.Mushroom?Mycology.Profiles[s.Fungus.Species].Name:Model.Data.plants[s.Plant.Plant].name;
                var cty=ClimateCatalog.For(s.City);
                string sensTxt="";
                if(!s.Mushroom&&fit!=null){var ws=Model.AnalyzeWeightSensitivity(s.Plant);sensTxt="Ağırlık duyarlılığı (200 Monte Carlo): "+ws.MinScore+"–"+ws.MaxScore+" / 100 (en düşük puanlı grup: "+ws.WeakestGroup+")";}
                var sb=new System.Text.StringBuilder();
                sb.AppendLine("<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'><title>HidroLab Raporu</title>");
                sb.AppendLine("<style>body{font-family:Segoe UI,sans-serif;max-width:900px;margin:24px auto;color:#1f3327;line-height:1.5}h1,h2{color:#1e4537}table{width:100%;border-collapse:collapse;margin:12px 0}th,td{border:1px solid #d6e1d4;padding:8px;text-align:left}th{background:#e3ece1}.note{background:#f4f7f0;padding:12px;border-left:4px solid #276341;margin:12px 0}</style></head><body>");
                sb.AppendLine("<h1>HidroLab • Sera &amp; Mantar Analiz Raporu</h1>");
                sb.AppendLine("<p><strong>Tarih:</strong> "+DateTime.Now.ToString("dd.MM.yyyy HH:mm")+" · <strong>Konum:</strong> "+cty.Name+" ("+cty.Source+") · <strong>Tür:</strong> "+spName+"</p>");
                sb.AppendLine("<h2>1. Özet Göstergeler</h2><table><tr><th>Ölçüt</th><th>Sonuç</th></tr>");
                sb.AppendLine("<tr><td>Ayar uyumu</td><td>"+SettingsFitText()+"</td></tr>");
                sb.AppendLine("<tr><td>Yıllık uyum · simülasyon</td><td>"+AnnualFitText(layout,fit)+"</td></tr>");
                sb.AppendLine("<tr><td>Uygulanan yerleşim</td><td>"+layout.Racks+" raf × "+layout.Tiers+" kat · "+layout.Lines+" "+LineName()+" · "+layout.Sites.ToString("N0",Model.Culture)+" yer</td></tr>");
                sb.AppendLine("<tr><td>Sezonluk taze verim ("+s.Harvest.SeasonDays+" gün)</td><td>"+production.YieldText(production.Season.Low,production.Season.High)+"</td></tr>");
                if(s.Mushroom)sb.AppendLine("<tr><td>Mantar partisi kapasitesi</td><td>"+layout.Racks+" raf × "+layout.Tiers+" kat · "+MushroomBatchText(production)+"</td></tr>");
                sb.AppendLine("<tr><td>Yıllık hasat planı / toplam verim</td><td>"+(production.YieldMissing?production.MissingReason:production.Year.Events.Count+" tur ("+production.Year.Complete+" parti) · "+production.YieldText(production.Year.Low,production.Year.High))+"</td></tr>");
                sb.AppendLine("<tr><td>Günlük ortalama elektrik ("+electricity.OperatingDays+" açık gün)</td><td>"+Kwh(electricity.AverageOperatingDay.Value)+"</td></tr>");
                sb.AppendLine("<tr><td>Sezonluk elektrik ("+s.Harvest.SeasonDays+" gün)</td><td>"+Kwh(electricity.Season.Total.Value)+"</td></tr>");
                sb.AppendLine("<tr><td>Yıllık elektrik ("+electricity.Start.ToString("dd.MM.yyyy")+" – "+electricity.YearEnd.ToString("dd.MM.yyyy")+")</td><td>"+Kwh(electricity.Year.Total.Value)+"</td></tr>");
                sb.AppendLine("<tr><td>Aylık elektrik duyarlılık bandı</td><td>"+Kwh(energy.MonthlyLow)+" – "+Kwh(energy.MonthlyHigh)+" (U ±%"+Model.F(s.House["uUncertainty"])+", ±"+Model.F(s.House["tempUncertainty"])+" °C)</td></tr>");
                if(!s.Mushroom)sb.AppendLine("<tr><td>Terleme &amp; VPD (günlük)</td><td>"+Model.F(energy.TranspirationLitersPerDay)+" L/gün · "+Kwh(energy.LatentCool)+" gizli ısı · VPD "+Model.F(energy.IndoorVpdKpa)+" kPa</td></tr>");
                else sb.AppendLine("<tr><td>Mantar solunum ısısı ve CO₂</td><td>"+Kwh(energy.MetabolicHeat)+" ısıl/gün · "+Model.F(energy.MetabolicCo2GramsPerHour)+" g CO₂/sa</td></tr>");
                sb.AppendLine("</table>");
                if(!string.IsNullOrEmpty(sensTxt))sb.AppendLine("<div class='note'>"+sensTxt+"</div>");
                sb.AppendLine("<h2>2. Varsayımlar, Sınırlar ve Kalibrasyon Uyarısı</h2><div class='note'>Bu çıktılar ön tasarım tahminidir. Saha sıcaklık ve elektrik sayaç kayıtlarıyla kalibre edilmeden yatırım kararı için tek başına kullanılmamalıdır. Uyum puanı (0–100) olasılık veya garanti edilen verim oranı değildir.</div>");
                AppendInvestmentReport(sb);AppendBioReport(sb);sb.AppendLine("</body></html>");
                File.WriteAllText(sfd.FileName,sb.ToString(),System.Text.Encoding.UTF8);
                status.Text="Rapor dışa aktarıldı: "+Path.GetFileName(sfd.FileName);
                try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName){UseShellExecute=true});}catch{}
            }
        }
    }
}
