using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    sealed class MetricCard : Button {
        public string Caption="",Value="";
        readonly Color accent,background;
        readonly ToolTip tip=new ToolTip();
        public string ActionHint="";
        public MetricCard(Color ink,Color paper){
            accent=ink;background=paper;DoubleBuffered=true;ResizeRedraw=true;Dock=DockStyle.Fill;Margin=new Padding(3,0,3,0);
            FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;TabStop=true;
        }
        public void Set(string caption,string value){
            Caption=caption;Value=value;AccessibleName=caption+"  ·  "+value;AccessibleDescription=ActionHint;
            tip.SetToolTip(this,AccessibleName+"\n"+ActionHint);Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(background);
            using(var p=new Pen(Color.FromArgb(210,222,216)))g.DrawRectangle(p,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));
            using(var b=new SolidBrush(accent))g.FillRectangle(b,0,0,4,Height);
            var caps=new Rectangle(12,4,Math.Max(1,Width-38),Math.Max(17,Height/3-2));
            var val=new Rectangle(12,caps.Bottom,Math.Max(1,Width-20),Math.Max(19,Height-caps.Bottom-3));
            var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
            using(var f=Style.Font(13,true))TextRenderer.DrawText(g,Caption,f,caps,Style.Muted,flags);
            float sz=Math.Min(25,Math.Max(18,val.Height-4));
            while(sz>13){using(var f=Style.Font(sz,true)){if(TextRenderer.MeasureText(g,Value,f,Size.Empty,TextFormatFlags.NoPadding).Width<=val.Width)break;}sz--;}
            using(var f=Style.Font(sz,true))TextRenderer.DrawText(g,Value,f,val,accent,flags);
            using(var f=Style.Font(20,true))TextRenderer.DrawText(g,"›",f,new Rectangle(Width-20,0,18,22),accent,flags);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-3),accent,background);
        }
        protected override void Dispose(bool disposing){if(disposing)tip.Dispose();base.Dispose(disposing);}
    }

    sealed class YieldChart : Control {
        HarvestResult data;
        public YieldChart(){DoubleBuffered=true;ResizeRedraw=true;Dock=DockStyle.Fill;AccessibleName="Aylık hasat miktarı grafiği";}
        public void Set(HarvestResult r){data=r;AccessibleDescription="Sezon verimi · "+r.YieldText(r.Season.Low,r.Season.High);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Color.FromArgb(246,249,244));if(data==null||Width<160||Height<76)return;
            if(data.YieldMissing){
                using(var font=Style.Font(14,true))TextRenderer.DrawText(g,data.MissingReason,font,ClientRectangle,Style.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
                return;
            }
            var fg=Color.FromArgb(37,102,77);var off=Color.FromArgb(134,160,170);
            int x0=53,x1=Width-13,y0=24,y1=Height-25;
            double max=Math.Max(.01,data.Months.Max(m=>m.Year.High));
            double power=Math.Pow(10,Math.Floor(Math.Log10(max)));double ceiling=Math.Ceiling(max/power*2)*power/2;
            using(var f=Style.Font(11))using(var b=new SolidBrush(Style.Muted))using(var line=new Pen(Style.Line)){
                g.DrawString("kg",f,b,8,2);g.DrawString("■ Sezon içi",f,Brushes.DarkGreen,x0,2);g.DrawString("■ Sezon sonrası",f,Brushes.SlateGray,x0+88,2);
                if(Width>430)g.DrawString("Sütun üst tahmin, çizgi alt tahmin",f,b,x0+202,2);
                for(int i=0;i<=2;i++){int y=y1-(y1-y0)*i/2;g.DrawLine(line,x0,y,x1,y);
                    string tick=(ceiling*i/2).ToString(ceiling<1?"0.##":"#,##0.#",Model.Culture);
                    TextRenderer.DrawText(g,tick,f,new Rectangle(0,y-9,x0-5,18),Style.Muted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);}
                float slot=(x1-x0)/(float)data.Months.Count;
                for(int i=0;i<data.Months.Count;i++){var m=data.Months[i];float x=x0+slot*(i+.5f),bar=slot*.58f;
                    float inH=(float)(m.Season.High/ceiling*(y1-y0)),outH=(float)(m.Year.High/ceiling*(y1-y0));
                    using(var a=new SolidBrush(off))if(outH>0)g.FillRectangle(a,x-bar/2,y1-outH,bar,outH);
                    using(var a=new SolidBrush(fg))if(inH>0)g.FillRectangle(a,x-bar/2,y1-inH,bar,inH);
                    if(m.Year.Low<m.Year.High){
                        float lower=y1-(float)(m.Year.Low/ceiling*(y1-y0));
                        using(var halo=new Pen(Color.White,4))g.DrawLine(halo,x-bar/2-1,lower,x+bar/2+1,lower);
                        using(var mark=new Pen(Style.Ink,2))g.DrawLine(mark,x-bar/2-1,lower,x+bar/2+1,lower);
                    }
                    string label=m.Month.ToString(slot>=31?"MMM":"MM",Model.Culture);
                    TextRenderer.DrawText(g,label,f,new Rectangle((int)(x-slot/2),y1+2,(int)slot+1,20),Style.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
                }
            }
        }
    }

    public sealed partial class StudioForm {
        readonly MetricCard[] cards={
            new MetricCard(Color.FromArgb(32,101,72),Color.FromArgb(233,243,230)),
            new MetricCard(Color.FromArgb(127,82,42),Color.FromArgb(251,245,234)),
            new MetricCard(Color.FromArgb(28,89,68),Color.FromArgb(240,247,241)),
            new MetricCard(Color.FromArgb(46,83,91),Color.White)
        };
        readonly Panel harvestFields=new Panel();
        readonly YieldChart yieldChart=new YieldChart();
        readonly DataGridView yieldGrid=Grid("Ay","Sezon içi tur","Sezon içi ürün","Aylık tur","Aylık toplam ürün");
        readonly Label harvestTitle=Title("Üretim takvimi"),harvestDates=Style.Label("",13),
            harvestSummary=Style.Label("",13,true);
        readonly TableLayoutPanel harvestSplit=GridTable(60,40);
        readonly Panel calendarPane=new Panel{Dock=DockStyle.Fill},editPane=new Panel{Dock=DockStyle.Fill};
        readonly Button compactSwitch=Style.Button("Plan ayarları"),eventButton=Style.Button("Hasat tarihleri"),referenceButton=Style.Button("Veri ve yöntem");
        readonly ToolTip harvestTips=new ToolTip();
        HarvestResult production;bool settingsOnSmall;
        void OpenHarvest(){
            if(production.SuitabilityMissing){tabs.SelectedTab=culturePage;return;}
            settingsOnSmall=production.MissingFungusBE;tabs.SelectedTab=harvestPage;FitHarvest();
            if(!settingsOnSmall)yieldGrid.Focus();
        }
        void BuildHarvest(){
            cards[0].Click+=(o,e)=>OpenHarvest();cards[2].Click+=(o,e)=>OpenHarvest();
            cards[1].Click+=(o,e)=>{if(!production.YieldMissing&&production.Year.Events.Count>0)ShowHarvestEvents();else OpenHarvest();};
            cards[3].Click+=(o,e)=>ShowFitBreakdown();
            var root=Style.Table(1,2);Style.Row(root,42);Style.Row(root,-1);harvestPage.Controls.Add(root);
            var toolbar=Style.Table(4,1);Style.Column(toolbar,100);
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.Controls.Add(harvestTitle,0,0);int col=1;foreach(Button b in new[]{eventButton,referenceButton,compactSwitch}){b.Width=130;b.Height=32;b.Margin=new Padding(4,3,2,3);toolbar.Controls.Add(b,col++,0);}
            root.Controls.Add(toolbar,0,0);root.Controls.Add(harvestSplit,0,1);harvestSplit.Controls.Add(calendarPane,0,0);harvestSplit.Controls.Add(editPane,1,0);
            var sheet=Style.Table(1,4);sheet.Padding=new Padding(2,0,8,0);Style.Row(sheet,30);sheet.RowStyles.Add(new RowStyle(SizeType.Percent,38));
            sheet.RowStyles.Add(new RowStyle(SizeType.Percent,62));Style.Row(sheet,58);calendarPane.Controls.Add(sheet);
            sheet.SizeChanged+=(o,e)=>{
                var row=sheet.RowStyles[1];
                bool small=sheet.ClientSize.Height<305;
                var kind=small?SizeType.Absolute:SizeType.Percent;
                float height=small?84:38;
                if(row.SizeType!=kind||row.Height!=height){row.SizeType=kind;row.Height=height;}
            };
            sheet.Controls.Add(harvestDates,0,0);sheet.Controls.Add(yieldChart,0,1);yieldGrid.AccessibleName="Aylık hasat çizelgesi";sheet.Controls.Add(yieldGrid,0,2);sheet.Controls.Add(harvestSummary,0,3);
            yieldGrid.Columns[0].FillWeight=78;yieldGrid.Columns[1].FillWeight=63;yieldGrid.Columns[2].FillWeight=106;yieldGrid.Columns[3].FillWeight=63;yieldGrid.Columns[4].FillWeight=106;
            yieldGrid.ColumnHeadersHeight=39;yieldGrid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;
            harvestFields.Dock=DockStyle.Fill;editPane.Controls.Add(harvestFields);
            eventButton.Click+=(o,e)=>ShowHarvestEvents();referenceButton.Click+=(o,e)=>ShowHarvestReference();
            compactSwitch.Click+=(o,e)=>{settingsOnSmall=!settingsOnSmall;FitHarvest();};
            harvestSplit.SizeChanged+=(o,e)=>FitHarvest();
        }
        void FitHarvest(){
            if(harvestSplit.Width<5)return;bool compact=harvestSplit.Width<885;
            compactSwitch.Visible=compact;compactSwitch.Text=settingsOnSmall?"Takvime dön":"Plan ayarları";
            bool singleEdit=compact&&settingsOnSmall;
            calendarPane.Visible=!singleEdit;editPane.Visible=!compact||singleEdit;
            var cols=harvestSplit.ColumnStyles;float left=compact?(singleEdit?0:100):60;
            if(cols[0].Width!=left){harvestSplit.SuspendLayout();cols[0].Width=left;cols[1].Width=100-left;harvestSplit.ResumeLayout(true);}
        }
        void HarvestChanged(){if(s.ModelRevision==8||s.Mushroom)RefreshAll();else{RefreshProduction();UpdateTitle();}}
        void BatchInputs(InputPane pane,string controlKey){
            pane.Choice("Parti kapasitesi",new[]{Pair("racks","Rafları doldur"),Pair("stock","Stokla sınırla")},s.Harvest.LimitSubstrate?"stock":"racks",value=>{
                s.Harvest.LimitSubstrate=value=="stock";BindAll();
            });
            if(s.Harvest.LimitSubstrate)
                targetControls[controlKey]=pane.Number(Catalog.InputFor("fungus","batchKg"),s.Fungus.Values["batchKg"],kg=>{s.Fungus.Values["batchKg"]=kg;LinkedRefresh();});
        }
        string MushroomBatchText(HarvestResult r){
            string amount=r.Planted.ToString("N0",Model.Culture)+" kap × "+Model.F(s.Harvest.DryPerUnit)+" kg = "+Model.F(r.DryKg)+" kg kuru substrat/parti";
            return amount+(r.Batch.StockLimited?" · stok sınırı ("+r.Batch.Planned.ToString("N0",Model.Culture)+" yer)":"");
        }
        void BindHarvest(){
            var panel=new InputPane(harvestFields);var plan=s.Harvest;string key=HarvestPlan.Key(s);var p=HarvestCatalog.Data.Profiles[key];var v=BioCatalog.Values(s);
            panel.Group("Sezon ve işletme");
            var date=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",Dock=DockStyle.Fill,AccessibleName="Sezon başlangıcı",
                MinDate=new DateTime(1900,1,1),MaxDate=new DateTime(9900,12,31),Value=plan.Start(),Font=Style.Font(13),Margin=new Padding(1,4,1,2)};
            panel.Field("Sezon başlangıcı",date);date.ValueChanged+=(o,e)=>{plan.StartDate=date.Value.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);HarvestChanged();};
            panel.Number(Catalog.InputFor("harvestInput","season"),plan.SeasonDays,x=>{plan.SeasonDays=(int)x;HarvestChanged();});
            panel.Choice("Yıllık çalışma",new[]{Pair("full","Yıl boyu"),Pair("season","Yalnız sezonda")},plan.YearRound?"full":"season",x=>{plan.YearRound=x=="full";HarvestChanged();});
            panel.Number(Catalog.InputFor("harvestInput","turn"),plan.Turnaround,x=>{plan.Turnaround=(int)x;HarvestChanged();});
            panel.Group("Ürün takvimi");
            bool fungus=s.Mushroom&&s.ModelRevision==8;
            if(fungus)panel.Note(FungusYieldBasis(s),63);else panel.Note(p.Origin+" • "+p.Method,37);
            if(fungus&&(v.MeasuredBE&&!v.RecordedDry.HasValue||!BioCatalog.HasLocalYield(s)&&BioCatalog.Pair(s)==null)){
                string keyTrial=BioCatalog.SuggestedTrial(s.Fungus);var trial=BioCatalog.Data.Pairs[keyTrial];
                string description=trial.RecipeName??Mycology.Substrates[keyTrial.Split('.')[1]];
                var apply=Style.Button("Deneyi kullan · "+description);
                apply.AccessibleName="Yayımlanmış BE verisini kullan";apply.Dock=DockStyle.Fill;
                apply.Click+=(o,e)=>{BioCatalog.UsePublished(s);BindAll();};panel.Wide(apply,42);
            }
            if(fungus&&!v.MeasuredBE&&!BioCatalog.HasLocalYield(s)){
                var trial=BioCatalog.Pair(s);
                if(trial!=null){
                    var publication=Catalog.Data.sources[trial.Source];
                    var link=new LinkLabel{Text="BE araştırmasını aç · "+publication.year,AccessibleName="Yayımlanmış BE araştırması",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(4,0,0,0)};
                    link.LinkClicked+=(o,e)=>OpenLink(publication.url);panel.Wide(link,27);
                }
            }
            double incubation;double referenceFirst=s.ModelRevision==8&&s.Mushroom?BioCatalog.FirstFungus(s,out incubation):v.FirstDays;
            if(p.Perennial)panel.Choice("Taçların durumu",new[]{Pair("new","Yeni dikim"),Pair("old","Hasada hazır")},v.Established?"old":"new",x=>{plan.Edit(s).Established=x=="old";BindHarvest();HarvestChanged();});
            if(!(p.Perennial&&v.Established)&&!(s.ModelRevision==8&&!s.Mushroom&&s.ThermalOverrides.ContainsKey(key)))panel.Number(Catalog.InputFor("harvestInput","first",s.ModelRevision==8?"Referans iklimde ilk hasat":null),Math.Round(referenceFirst,MidpointRounding.AwayFromZero),x=>{var changed=plan.Edit(s);changed.FirstDays=(int)x;changed.CustomFirst=true;HarvestChanged();});
            panel.Number(Catalog.InputFor("harvestInput","picks"),v.Picks,x=>{var changed=plan.Edit(s);changed.Picks=(int)x;changed.CustomPicks=true;HarvestChanged();});
            panel.Number(Catalog.InputFor("harvestInput","gap"),v.Interval,x=>{var changed=plan.Edit(s);changed.Interval=(int)x;changed.CustomInterval=true;HarvestChanged();});
            panel.Group(s.Mushroom?"Kuru substrat ve taze verim":"Kapasite ve taze verim");
            panel.Number(Catalog.InputFor("harvestInput","occupied"),plan.Occupancy,x=>{plan.Occupancy=x;HarvestChanged();});
            panel.Number(Catalog.InputFor("harvestInput","density"),v.Density,x=>{plan.Edit(s).Density=x;HarvestChanged();});
            if(s.Mushroom){
                BatchInputs(panel,"harvestBatch");
                panel.Number(Catalog.InputFor("harvestInput","perunit"),plan.DryPerUnit,x=>{plan.DryPerUnit=x;HarvestChanged();});
                var choices=new[]{Pair("source","Yayımlanmış deney"),Pair("range","Kendi BE aralığım"),Pair("record","Tartılmış parti BE")};
                panel.Choice("Verim dayanağı",choices,v.MeasuredBE?"record":v.CustomYield?"range":"source",x=>{
                    var change=plan.Edit(s);change.MeasuredBE=x=="record";change.CustomYield=x=="range";
                    if(x=="source"){change.Low=p.Values.Low;change.High=p.Values.High;}
                    if(x=="range"){change.Low=v.Low;change.High=v.High;}
                    BindAll();
                });
            }
            if(fungus&&v.MeasuredBE){
                panel.Note("Kuru substrat ile aynı partide tartılan toplam taze ürünü girin.",42);
                var dryInput=Catalog.InputFor("fungus","dryWeight");
                double fresh=v.RecordedFresh??0,dry=v.RecordedDry??dryInput.Default;
                panel.Number(dryInput,dry,x=>dry=x);
                panel.Number(Catalog.InputFor("fungus","freshYield"),fresh,x=>fresh=x);
                var save=Small("Parti ölçümünü kaydet",185,()=>{var record=plan.Edit(s);record.RecordedDry=dry;record.RecordedFresh=fresh;BindAll();});
                panel.Wide(save,35);
            }
            if(!s.Mushroom||!v.MeasuredBE&&(!fungus||v.CustomYield)){
                string label=s.Mushroom?"Biyolojik etkinlik":"Parti toplamı";
                var low=panel.Number(Catalog.InputFor("harvestInput",s.Mushroom?"fungusYield":"plantYield",label+" alt"),v.Low,x=>{var edit=plan.Edit(s);if(!edit.CustomYield)edit.High=v.High;edit.Low=x;edit.CustomYield=true;HarvestChanged();});
                var high=panel.Number(Catalog.InputFor("harvestInput",s.Mushroom?"fungusYield":"plantYield",label+" üst"),v.High,x=>{var edit=plan.Edit(s);if(!edit.CustomYield)edit.Low=v.Low;edit.High=x;edit.CustomYield=true;HarvestChanged();});
                // A range is edited without replacing a user's opposite bound.
                low.Maximum=high.Value;high.Minimum=low.Value;
                low.ValueChanged+=(o,e)=>high.Minimum=low.Value;high.ValueChanged+=(o,e)=>low.Maximum=high.Value;
            }
            panel.Number(Catalog.InputFor("harvestInput","loss"),plan.Loss,x=>{plan.Loss=x;HarvestChanged();});
            panel.Note("Yoğunluk 0 olduğunda yer sayısını sera planı belirler.",43);
            var reset=Small(fungus?"Bu reçeteyi kataloğa döndür":"Türün katalog değerlerine dön",210,()=>{plan.RestoreDefaults(s);BindAll();});reset.Dock=DockStyle.Fill;panel.Wide(reset,36);
        }
        void RefreshProduction(){
            if(binding||layout==null)return;production=energy!=null&&energy.BioYear!=null?energy.BioYear.Harvest:Harvest.Estimate(s,layout,fit);var p=s.Harvest;var r=production;
            string key=HarvestPlan.Key(s),name=s.Mushroom?Mycology.Profiles[key].Name:Model.Data.plants[key].name;
            cards[0].ActionHint=cards[2].ActionHint=r.YieldMissing?r.MissingReason:"Hasat planındaki aylık dağılımı aç";
            cards[1].ActionHint=!r.YieldMissing&&r.Year.Events.Count>0?"Hasat tarihlerini ve parti miktarlarını aç":cards[0].ActionHint;
            if(!r.YieldMissing)cards[1].ActionHint+="\n"+r.Year.ScheduledTours+" planlı tur · "+r.Year.BiologicalTours+" biyolojik tur · "+r.Year.Events.Count+" pazarlanabilir tur";
            cards[3].ActionHint=layout.Sites==0?"Sera planını kontrol et":fit==null?"Yetiştirme ayarlarını kontrol et":"Ayarlarla karşılaştır ve aylık uyumu incele";
            cards[0].Set("Sezonluk verim",r.YieldText(r.Season.Low,r.Season.High));
            cards[1].Set("Yıllık satılabilir hasat",r.YieldMissing?r.YieldText(0,0):r.Year.Events.Count+" tur · "+r.Year.Complete+" parti");
            cards[2].Set("Yıllık toplam verim",r.YieldText(r.Year.Low,r.Year.High));
            cards[3].Set("Yıllık uyum · simülasyon",AnnualFitText(layout,fit));
            UpdateElectricity();
            harvestTitle.Text=name+" • Hasat planı";harvestDates.Text=r.Start.ToString("d MMM yyyy",Model.Culture)+" – "+r.SeasonEnd.ToString("d MMM yyyy",Model.Culture)+"   ·   "+p.SeasonDays+" gün   ·   "+(p.YearRound?"Yıl boyu işletme":"Yalnız seçili sezon");
            yieldChart.Set(r);yieldGrid.Rows.Clear();
            foreach(var m in r.Months)yieldGrid.Rows.Add(m.Month.ToString("MMM yyyy",Model.Culture),r.YieldMissing?"—":m.Season.Events.Count.ToString(),r.YieldText(m.Season.Low,m.Season.High),r.YieldMissing?"—":m.Year.Events.Count.ToString(),r.YieldText(m.Year.Low,m.Year.High));
            yieldGrid.ClearSelection();
            string cap=s.Mushroom?layout.Racks+" raf × "+layout.Tiers+" kat · "+MushroomBatchText(r):r.Planted.ToString("N0",Model.Culture)+" bitki/parti";
            harvestSummary.Text=cap+(s.Mushroom?"":"   •   Sezonda "+r.Season.Events.Count+" tur   •   Yılda "+r.Year.Complete+" tam parti")+"\n"+
                (r.Year.Events.Count>0?"Planlanan ilk hasat "+r.Year.Events[0].Date.ToString("dd MMM yyyy",Model.Culture)+"   •   Yıllık taze ürün "+r.YieldText(r.Year.Low,r.Year.High):r.NoGrowth?"Deneyde bu reçetede misel ve hasat görülmedi.":r.Planted==0?"Üretime ayrılan yer veya substrat tam birime yetmiyor.":"Açık günlerde hasat edilebilir ürün oluşmadı.");
            if(r.YieldMissing)harvestSummary.Text=cap+"\n"+r.MissingReason;
            else if(r.Year.ScheduledTours>r.Year.Events.Count)
                harvestSummary.Text=cap+"\nYılda "+r.Year.ScheduledTours+" planlı tur · "+r.Year.BiologicalTours+" biyolojik tur · "+r.Year.Events.Count+" satılabilir tur (gram hassasiyeti)";
            harvestTips.SetToolTip(harvestSummary,harvestSummary.Text);eventButton.Enabled=!r.YieldMissing&&r.Year.Events.Count>0;
        }
        void ShowHarvestEvents(){
            using(var d=HarvestDialog("Hasat tarihleri")){
                var grid=Grid("Tarih","Parti","Partideki tur","Dönem","Taze ürün");d.Controls.Add(grid);
                foreach(var e in production.Year.Events)grid.Rows.Add(e.Date.ToString("dd MMM yyyy",Model.Culture),e.Batch,e.Pick,e.Date<=production.SeasonEnd?"Sezon":"Sezon sonrası",production.YieldText(e.Low,e.High));
                d.ShowDialog(this);
            }
        }
        Form HarvestDialog(string title){return new Form{Text=title,Font=Style.Font(14),Size=new Size(725,505),MinimumSize=new Size(435,300),ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent,Padding=new Padding(12),BackColor=Color.White};}
        void ShowHarvestReference(){
            string key=HarvestPlan.Key(s);var profile=HarvestCatalog.Data.Profiles[key];var v=s.Harvest.For(key);var r=production;
            using(var d=HarvestDialog("Hasat verileri ve yöntem")){
                var txt=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,DetectUrls=true,BackColor=Color.White,BorderStyle=BorderStyle.None,Font=Style.Font(15)};
                string name=s.Mushroom?Mycology.Profiles[key].Name:Model.Data.plants[key].name;
                string mass=s.Mushroom?"Taze ürün = kap sayısı × kap başına kuru kg × biyolojik etkinlik / 100.":"Taze ürün = kullanılabilen bitki sayısı × bitki başına tam parti gramı / 1000.";
                if(s.ModelRevision==8){txt.Text=BioNotes()+"\n\n"+mass+(s.Mushroom?" "+MushroomBatchText(r)+". Raf alanı, yoğunluk ve doluluk kap sayısını belirler. Stok sınırı seçilirse kuru stok yalnız tam kaplara ayrılır.":" Doluluk, fiziksel kapasite ve satış kaybı sezon hesabına uygulanır. Her parti hasadında dalga payları kullanılır.");
                    txt.LinkClicked+=(o,e)=>OpenLink(e.LinkText);d.Controls.Add(txt);d.ShowDialog(this);return;}
                txt.Text=name+" • "+profile.Method+"\n\n"+profile.Note+"\n\n"+
                    "Katalog profili    "+profile.Values.FirstDays+" gün • tam partide "+Model.F(profile.Values.Low)+"–"+Model.F(profile.Values.High)+(s.Mushroom?" % BE":" g/bitki")+
                    "\nGeçerli ayar    "+(s.Harvest.Overrides.ContainsKey(key)?"Bu senaryoda düzenlendi.":"Katalog ve takvim varsayımları. Değerlerin kaynak durumu İnceleme bölümündeki Veri kataloğunda yer alır.")+"\n\n"+
                    mass+" Yoğunluk sınırı raf yüzeyine uygulanır. Geometri, doluluk ve mantarda partiye ayrılan kuru substrat kullanılabilen yer sayısını sınırlar. İlave kayıp son kütleden düşülür.\n\n"+
                    "Sezon    "+r.Start.ToString("dd.MM.yyyy")+" – "+r.SeasonEnd.ToString("dd.MM.yyyy")+"\nYıllık dönem    "+r.Start.ToString("dd.MM.yyyy")+" – "+r.YearEnd.ToString("dd.MM.yyyy")+
                    "\nBir tur aynı partideki tüm yerlerin tek toplamasıdır. İlk gün 1 sayılır. Bir parti son turunda tamamlanır. Takvim partileri peş peşe yerleştirir. Yılın yalnız bir bölümünde işletme seçilirse kalan günlerde üretim sıfırdır.\n\n"+
                    ((profile.Shares!=null&&profile.Shares.Length==v.Picks)?"Partinin taze kütlesi kaynakta bildirilen dalga paylarıyla bölünür.":"Tam parti kütlesi toplama turlarına eşit bölünür. Dağılım bir planlama varsayımıdır.")+
                    (s.ModelRevision==8?"\n\n"+BioNotes()+"\n\n":" Her hasat turunun kütlesi, o ayın simüle edilen uygunluk yüzdesiyle (aylık uyum % / 100) ölçeklenir; bu doğrusal bir ön tasarım yaklaşımıdır. Çeşit, ışık, sıcaklık ve işletme kayıpları gerçek hasadı etkiler.\n\n")+
                    string.Join("\n\n",profile.Sources.Select(id=>string.Join("\n",HarvestCatalog.Data.Sources[id])));
                txt.LinkClicked+=(o,e)=>OpenLink(e.LinkText);d.Controls.Add(txt);d.ShowDialog(this);
            }
        }
    }
}
