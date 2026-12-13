using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        readonly TabPage financePage=new TabPage("Ekonomi");
        readonly DataGridView financeTotals=Grid("Kalem","Tutar veya sonuç","Miktar × birim fiyat");
        readonly TabControl financePages=new TabControl{Dock=DockStyle.Fill};
        readonly DataGridView cashGrid=Grid("Dönem","Satılan kg","Gelir TL","İşletme TL","Borç TL","Yenileme TL","Net nakit TL");
        FinanceRisk latestFinanceRisk;int financeSeed;
        readonly Label financeInfo=Style.Label("",13);
        readonly Button prices=Style.Button("Fiyat ve giderler"),checkOutput=Style.Button("Verimi tamamla");
        readonly Label[] financeValues={Style.Label("",17,true),Style.Label("",17,true),Style.Label("",17,true),Style.Label("",17,true)};
        static string Amt(double value){return double.IsNaN(value)||double.IsInfinity(value)?"—":value.ToString("N2",Model.Culture);}
        static TabPage Page(TabControl tabs,string title,Control content){
            var p=new TabPage(title){Padding=new Padding(5),BackColor=Color.White};tabs.TabPages.Add(p);content.Dock=DockStyle.Fill;p.Controls.Add(content);return p;
        }
        void BuildFinance(){
            var t=Style.Table(1,4);Style.Row(t,43);Style.Row(t,56);Style.Row(t,46);Style.Row(t,-1);financePage.Controls.Add(t);
            var bar=Bar();prices.Width=142;prices.Click+=(o,e)=>EditFinance();bar.Controls.Add(prices);
            checkOutput.Width=145;checkOutput.Click+=(o,e)=>OpenHarvest();bar.Controls.Add(checkOutput);
            bar.Controls.Add(Small("Kârlılık riski",117,()=>DecisionRuns(false)));
            bar.Controls.Add(Small("Tasarım araması",138,()=>DecisionRuns(true)));bar.Controls.Add(Small("Senaryo kıyası",126,CompareScenariosDialog));t.Controls.Add(bar,0,0);
            var summary=GridTable(25,25,25,25);
            var titles=new[]{"Başlangıç yatırımı","İlk yıl işletme gideri","İlk yıl satış geliri","İlk yıl faaliyet nakdi"};
            for(int i=0;i<titles.Length;i++){
                var tile=Style.Table(1,2);Style.Row(tile,22);Style.Row(tile,-1);tile.Margin=new Padding(3,0,3,0);
                tile.BackColor=i==3?Color.FromArgb(225,240,229):Color.FromArgb(241,246,241);tile.Padding=new Padding(7,0,4,0);
                tile.Controls.Add(Style.Label(titles[i],13,true),0,0);tile.Controls.Add(financeValues[i],0,1);
                financeValues[i].AccessibleName=titles[i];summary.Controls.Add(tile,i,0);
            }
            t.Controls.Add(summary,0,1);t.Controls.Add(financeInfo,0,2);
            Page(financePages,"Yatırım ve sonuçlar",financeTotals);Page(financePages,"Aylık nakit akışı",cashGrid);t.Controls.Add(financePages,0,3);
            financeTotals.Columns[1].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            financeTotals.Columns[1].HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleRight;
            for(int i=1;i<cashGrid.Columns.Count;i++)cashGrid.Columns[i].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        }
        void ShowAmount(int i,double amount){
            var value=financeValues[i];var formatted=Amt(amount);
            value.Text=formatted=="—"?formatted:formatted+" TL";
            value.ForeColor=amount<0?Color.FromArgb(150,57,35):Style.Ink;
            harvestTips.SetToolTip(value,value.AccessibleName+"   ·   "+value.Text+(i==3?"   ·   Gelir eksi işletme gideri, finansman öncesi":""));
        }
        static string CostBasis(InvestmentLine line){return line.Quantity.ToString("#,##0.##",Model.Culture)+" "+line.Unit+" × "+line.UnitPrice.ToString("#,##0.####",Model.Culture)+" TL/"+line.Unit;}
        void RefreshFinance(){
            latestFinanceRisk=null;financeTotals.Rows.Clear();cashGrid.Rows.Clear();
            var f=energy.BioYear==null?null:FinanceResult.Calculate(s,energy.BioYear);
            var inv=f==null?Investment.For(s,layout):f.Investment;
            var q=s.Finance.Quote(s);bool priceNeeded=f!=null&&q==null;
            prices.Text=priceNeeded?"Satış fiyatı gir":"Fiyat ve giderler";
            prices.BackColor=priceNeeded?Style.Green:Color.White;prices.ForeColor=priceNeeded?Color.White:Style.Green;
            checkOutput.Visible=f!=null&&energy.BioYear.Harvest.YieldMissing;
            financeInfo.ForeColor=f!=null&&!f.HasPrice?Color.FromArgb(134,68,20):Style.Muted;
            ShowAmount(0,inv.Total);ShowAmount(1,f==null?double.NaN:f.Months.Sum(m=>m.Operating));
            ShowAmount(2,f==null||!f.HasPrice?double.NaN:f.Months.Sum(m=>m.Revenue));ShowAmount(3,f==null?double.NaN:f.OperatingProfit);
            planCapital.Text="Başlangıç yatırımı  "+Amt(inv.Total)+" TL   ·   Maliyet dökümü ›";
            financeTotals.Rows.Add("Başlangıç yatırımı",Amt(inv.Total)+" TL");
            foreach(var line in inv.Lines)financeTotals.Rows.Add(line.Name,Amt(line.Amount)+" TL",CostBasis(line));
            if(f==null){financeInfo.Text="Sera ve ekipman metrajına göre yatırım. İşletme giderleri ve nakit akışı için Model 8 seçin.";return;}
            financeInfo.Text=energy.BioYear.Harvest.YieldMissing?energy.BioYear.Harvest.MissingReason+(q==null?" Satış fiyatı da gerekli.":""):q==null?"Gelir ve faaliyet nakdini hesaplamak için bu ürünün satış fiyatını girin.":(q.Source=="c.hal"?"12 Kasım 2026 Ankara hal bülteni":"Kullanıcı satış fiyatı")+" · "+Amt(q.Low)+"–"+Amt(q.High)+" TL/"+q.Unit+" · "+s.Finance.Rates["horizon"]+" yıllık nakit akışı · fiyat artışları ve iskonto aynı nominal/ reel temelde olmalı";
            if(CarbonPriceMissing())financeInfo.Text+=" · "+CarbonWarning;
            harvestTips.SetToolTip(financeInfo,financeInfo.Text);
            Action<string,double> money=(label,n)=>financeTotals.Rows.Add(label,Amt(n)+" TL");
            money("Başlangıç kredisi",f.Loan);money("Başlangıç özkaynağı",inv.Total-f.Loan);
            var ms=f.Months;money("Yıl · elektrik",ms.Sum(m=>m.Power));money("Yıl · su",ms.Sum(m=>m.Water));money("Yıl · gübre",ms.Sum(m=>m.Fertilizer));money("Yıl · CO₂ dozlama",ms.Sum(m=>m.Carbon));
            money("Yıl · tohum veya fide",ms.Sum(m=>m.Seed));money("Yıl · substrat",ms.Sum(m=>m.Substrate));money("Yıl · işçilik",ms.Sum(m=>m.Labour));
            money("Yıl · bakım ve diğer gider",ms.Sum(m=>m.Maintenance+m.Other));money("Yıllık doğrusal amortisman",ms.Sum(m=>m.Depreciation));
            money("Yıllık işletme gideri",ms.Sum(m=>m.Operating));money("Yıllık satış geliri",ms.Sum(m=>m.Revenue));money("Faaliyet nakdi (finansman öncesi)",f.OperatingProfit);money("Vergi öncesi muhasebe sonucu",f.AccountingProfit);money("Özkaynak net bugünkü değeri (NPV)",f.Npv);
            financeTotals.Rows.Add("Özkaynak iç verim oranı (IRR)",double.IsNaN(f.Irr)?"Tek bir oran hesaplanamadı":Amt(f.Irr)+" %");
            financeTotals.Rows.Add("Basit geri ödeme",double.IsNaN(f.Payback)?"Dönem içinde karşılanmadı / veri yok":Amt(f.Payback)+" yıl");
            financeTotals.Rows.Add("İşletme başa baş fiyatı",Amt(f.BreakEven)+" TL / birinci kalite eşdeğer kg");
            foreach(var m in f.Projection)cashGrid.Rows.Add(m.Start.ToString("dd.MM.yyyy"),Amt(m.Sold),Amt(m.Revenue),Amt(m.Operating),Amt(m.Debt),Amt(m.Renewal),Amt(m.Net));
        }
        void AppendInvestmentReport(System.Text.StringBuilder report){
            var inv=Investment.For(s,layout);
            report.Append("<h2>Başlangıç yatırımı</h2><table><tr><th>Kalem</th><th>Miktar × birim fiyat</th><th>Tutar</th></tr>");
            foreach(var line in inv.Lines)report.Append("<tr><td>").Append(line.Name).Append("</td><td>").Append(CostBasis(line)).Append("</td><td>").Append(Amt(line.Amount)).Append(" TL</td></tr>");
            report.Append("<tr><th>Toplam</th><td></td><th>").Append(Amt(inv.Total)).Append(" TL</th></tr></table>");
        }
        const string CarbonWarning="CO₂ fiyatı sıfır. Doz maliyeti giderlere yansımıyor.";
        bool CarbonPriceMissing(){
            return !s.Mushroom&&s.Bio["dynamicCarbon"]==1&&s.Bio["co2Injection"]>0&&s.Finance.Rates["co2Price"]==0;
        }
        void AppendFinanceReport(System.Text.StringBuilder report){
            var f=FinanceResult.Calculate(s,energy.BioYear);
            report.Append("<h2>Ekonomi</h2><p>Fiyat artışları ve iskonto varsayımlarıyla ").Append(s.Finance.Rates["horizon"]).Append(" yıl · başlangıç yatırımı ").Append(Amt(f.Investment.Total)).Append(" TL.");
            report.Append(" İlk yıl işletme gideri ").Append(Amt(f.Months.Sum(x=>x.Operating))).Append(" TL.");
            if(f.HasPrice)report.Append(" İlk yıl satış geliri ").Append(Amt(f.Months.Sum(x=>x.Revenue))).Append(" TL · finansman öncesi faaliyet nakdi ").Append(Amt(f.OperatingProfit)).Append(" TL · özkaynak NPV ").Append(Amt(f.Npv)).Append(" TL.");
            else report.Append(" Gelir hesabı için geçerli ürün miktarı ve satış fiyatı gerekir.");
            report.Append("</p>");
            if(!s.Mushroom&&s.Bio["dynamicCarbon"]==1){
                report.Append("<p>İlk yıl verilen CO₂ ").Append(Amt(energy.BioYear.Days.Sum(d=>d.Co2InjectedG)/1000)).Append(" kg · doz maliyeti ")
                    .Append(Amt(f.Months.Sum(m=>m.Carbon))).Append(" TL.</p>");
                if(CarbonPriceMissing())report.Append("<p class='note'>").Append(CarbonWarning).Append("</p>");
            }
            if(latestFinanceRisk!=null)report.Append("<p>").Append(latestFinanceRisk.Years).Append(" risk koşusunda, tohum ").Append(financeSeed)
                .Append(" · pozitif NPV olasılığı %").Append(Amt(latestFinanceRisk.Probability)).Append(" · NPV P10 / medyan / P90 (TL) ")
                .Append(string.Join(" / ",latestFinanceRisk.Npv.Select(Amt))).Append("</p>");
            if(latestFinanceRisk!=null&&latestFinanceRisk.Years<50)report.Append("<p>Az örnekle hesaplanan risk yüzdelikleri ön değerlendirme içindir.</p>");
        }
        void EditFinance(){
            using(var d=HarvestDialog("Ekonomi · fiyatlar ve işletme varsayımları")){
                d.Size=new Size(820,620);var t=Style.Table(1,2);Style.Row(t,-1);Style.Row(t,42);d.Controls.Add(t);
                var pages=new TabControl();t.Controls.Add(pages,0,0);pages.Dock=DockStyle.Fill;
                var plan=s.Snapshot().Finance;var original=plan.Quote(s);var q=original==null?new MarketQuote():original.Copy();bool priceEdited=false;
                var pricePanel=new Panel();Page(pages,"Ürün ve satış",pricePanel);var sale=new InputPane(pricePanel);
                sale.Group("Satış fiyatı · "+(original==null?"Fiyat girilmesi gerekiyor":original.Source=="c.hal"?"Ankara Toptancı Hali, 12 Kasım 2026":"Kullanıcı kaydı"));
                sale.Choice("Satış birimi",new[]{"kg","adet","bağ","paket"}.Select(x=>Pair(x,x)),q.Unit,x=>{q.Unit=x;priceEdited=true;});
                sale.Number(new Input("q1","Alt fiyat","TL/satış birimi",0,1e7,.01,0),q.Low,x=>{q.Low=x;priceEdited=true;});
                sale.Number(new Input("q2","Üst fiyat","TL/satış birimi",0,1e7,.01,0),q.High,x=>{q.High=x;priceEdited=true;});
                sale.Number(new Input("size","Bir satış biriminin kütlesi","kg",.0001,1000,.001,1),q.UnitKg,x=>{q.UnitKg=x;priceEdited=true;});
                sale.Choice("Satış kanalı",new[]{Pair("wholesale","Toptancı hali"),Pair("direct","Doğrudan satış"),Pair("contract","Sözleşmeli satış")},plan.Channel,x=>plan.Channel=x);
                var ratesPanel=new Panel();Page(pages,"Maliyet ve finansman",ratesPanel);var rates=new InputPane(ratesPanel);
                var sources=Grid("Girdi","Kaynak veya varsayım");Page(pages,"Fiyatların dayanağı",sources);
                var shellFields=new Dictionary<string,NumericUpDown>();
                Action enableShell=()=>{foreach(var field in shellFields)field.Value.Enabled=field.Key=="shell"?!plan.ItemizedShell:plan.ItemizedShell;};
                rates.Group("Başlangıç yatırımı");
                rates.Choice("Sera yapısını fiyatlandır",new[]{Pair("geometry","İskelet, örtü ve nakliye metrajı"),Pair("quote","Taban m² başına toplu teklif")},plan.ItemizedShell?"geometry":"quote",x=>{plan.ItemizedShell=x=="geometry";enableShell();});
                var refs=new List<string>();foreach(var p in Catalog.Inputs("finance")){
                    var par=Catalog.Data.parameters["finance."+p.Key];bool market=new[]{"quality","second","demand","demandSpread","wholesale","direct","contract"}.Contains(p.Key);
                    if(p.Key=="electric")rates.Group("İşletme");if(p.Key=="horizon")rates.Group("Analiz ve kredi");
                    var number=(market?sale:rates).Number(p,plan.Rates[p.Key],v=>plan.Rates[p.Key]=v);
                    if(new[]{"shell","structure","cover","delivery"}.Contains(p.Key))shellFields[p.Key]=number;
                    var cite=Catalog.Data.sources[par.source];sources.Rows.Add(p.Name,cite.title);refs.Add(cite.url);
                }
                enableShell();
                if(original!=null&&original.Source=="c.hal"){sources.Rows.Add("Ürün fiyatı",Catalog.Data.sources["c.hal"].title);refs.Add(Catalog.Data.sources["c.hal"].url);}
                sources.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0&&!string.IsNullOrEmpty(refs[e.RowIndex]))OpenLink(refs[e.RowIndex]);};
                var bar=Bar();var ok=Small("Senaryoya uygula",151);bar.Controls.Add(ok);var note=Style.Label("Kaynaklar Fiyatların dayanağı sekmesindedir.",12);bar.Controls.Add(note);t.Controls.Add(bar,0,1);
                ok.Click+=(o,e)=>{try{if(priceEdited){if(q.Unit=="kg")q.UnitKg=1;q.Source="user";q.Check();plan.Quotes[HarvestPlan.Key(s)]=q;}plan.Check();s.Finance=plan;d.DialogResult=DialogResult.OK;}catch(Exception ex){note.Text=ex.Message;}};
                if(d.ShowDialog(this)==DialogResult.OK)RefreshAll();
            }
        }
        static Label InlineCaption(string text){
            var label=Style.Label(text,13);label.Dock=DockStyle.None;label.AutoSize=true;label.Margin=new Padding(5,8,3,0);return label;
        }
        static NumericUpDown CountBox(string label,int min,int max,int val){return new NumericUpDown{AccessibleName=label,Minimum=min,Maximum=max,Value=val,Width=68};}
        void DecisionRuns(bool design){
            if(s.ModelRevision!=8){ShowBioSettings();return;}
            using(var d=HarvestDialog(design?"Tasarım araması · Pareto cephesi":"Kârlılık ve nakit akışı riski")){
                d.Size=new Size(1050,630);var t=Style.Table(1,4);Style.Row(t,48);Style.Row(t,design?52:1);Style.Row(t,-1);Style.Row(t,66);d.Controls.Add(t);
                var n=CountBox("Risk koşusu",5,design?100:500,design?5:50);var seed=CountBox("Tohum",0,999999,42);var run=Small("Hesapla",104);var stop=Small("Durdur",87);stop.Enabled=false;
                var apply=Small("Seçili tasarımı uygula",176);apply.Enabled=false;var bar=Bar();bar.Controls.Add(InlineCaption("Risk koşusu"));bar.Controls.Add(n);bar.Controls.Add(InlineCaption("Tohum"));bar.Controls.Add(seed);bar.Controls.Add(run);bar.Controls.Add(stop);if(design)bar.Controls.Add(apply);t.Controls.Add(bar,0,0);
                var bounds=new DesignBounds();var sizes=Bar();sizes.AutoScroll=true;bar.AutoScroll=true;if(design){
                    var minimum=new NumericUpDown{AccessibleName="Asgari yıllık medyan ürün (kg)",Minimum=0,Maximum=1000000000,DecimalPlaces=3,ThousandsSeparator=true,Width=121};
                    minimum.ValueChanged+=(o,e)=>bounds.MinAnnualKg=(double)minimum.Value;
                    sizes.Controls.Add(InlineCaption("En az kg/yıl (medyan)"));sizes.Controls.Add(minimum);
                    Action<string,int,int,int,Action<int>> input=(label,min,max,val,change)=>{sizes.Controls.Add(InlineCaption(label));var box=CountBox(label,min,max,val);box.Width=53;box.ValueChanged+=(o,e)=>change((int)box.Value);sizes.Controls.Add(box);};
                    input("En %",25,200,115,v=>bounds.WidthFactor=v/100.0);input("Boy %",25,200,125,v=>bounds.LengthFactor=v/100.0);input("Ek sıra",-10,10,1,v=>bounds.ExtraRows=v);
                    input("Ek kat",-5,5,1,v=>bounds.ExtraTiers=v);input("Işık %",10,250,120,v=>bounds.LampFactor=v/100.0);input("İklim gücü %",10,250,125,v=>bounds.HvacFactor=v/100.0);input("Nüfus",4,64,8,v=>bounds.Population=v);input("Nesil",1,20,2,v=>bounds.Generations=v);t.Controls.Add(sizes,0,1);
                }
                var grid=design?Grid("Durum","Taban m²","Raf × kat","Işık kW","Isı / soğ. kW","Yatırım TL","P10 NPV","Medyan NPV","NPV ≤ 0 %","Medyan kg","Yıl kWh","Yıl su L"):Grid("Ölçüt","P10","Medyan","P90");
                t.Controls.Add(grid,0,2);var info=Style.Label(design?"Latin hiperküp + NSGA-II · altı hedef, ortak risk koşuları. Fiziksel simülasyon sayısı nüfus × (nesil+1) × risk koşusu × analiz yılına kadar çıkar.":"Her örnekte her işletme yılı için ayrı hava ve aylık fiyat/talep çekilir; hasat eşiği proje boyunca sabittir. Kârlılık ölçütü özkaynak NPV > 0’dır.",13);t.Controls.Add(info,0,3);
                CancellationTokenSource active=null;
                Func<DesignOption> selection=()=>grid.CurrentRow==null?null:grid.CurrentRow.Tag as DesignOption;
                Action refreshAction=()=>{var item=selection();apply.Enabled=active==null&&item!=null&&item.Feasible;};
                if(design){
                    grid.CurrentCellChanged+=(o,e)=>refreshAction();
                    grid.Columns[0].FillWeight=150;
                    foreach(var box in sizes.Controls.OfType<NumericUpDown>().Concat(new[]{n,seed}))
                        box.ValueChanged+=(o,e)=>{if(active==null&&grid.Rows.Count>0){grid.Rows.Clear();apply.Enabled=false;info.Text="Arama ayarları değişti. Sonuçları güncellemek için Hesapla'yı seçin.";}};
                }
                run.Click+=async(o,e)=>{
                    if(active!=null)return;
                    int count=(int)n.Value,k=(int)seed.Value;
                    long years=(long)count*(int)s.Finance.Rates["horizon"]*(design?bounds.Population*(bounds.Generations+1):1);
                    long zoneYears=years*(int)s.Bio["zones"];
                    if(zoneYears>5000&&MessageBox.Show(this,"Üst sınır yaklaşık "+years.ToString("N0")+" işletme yılı ve "+zoneYears.ToString("N0")+" bölge-yılıdır. Hesaplama uzun sürebilir. Devam edilsin mi?","Hesaplama yükü",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    var cts=new CancellationTokenSource();active=cts;var token=cts.Token;var snapshot=s.Snapshot();
                    run.Enabled=sizes.Enabled=n.Enabled=seed.Enabled=apply.Enabled=false;stop.Enabled=true;grid.Rows.Clear();info.Text="Hesaplanıyor…";
                    var progress=new Progress<int>(v=>{if(!d.IsDisposed&&active==cts)info.Text=v+" / "+(design?bounds.Population*(bounds.Generations+1):count);});
                    try{if(design){
                        var rows=await Task.Run(()=>DesignSearch.Run(snapshot,bounds,count,k,token,((IProgress<int>)progress).Report),token);if(d.IsDisposed)return;
                        foreach(var x in rows){
                            int rowIndex=grid.Rows.Add(x.Status,Amt(x.Floor),x.Racks+" × "+x.Tiers,Amt(x.Lamp/1000),Amt(x.Scenario.House["heat"])+" / "+Amt(x.Scenario.House["cool"]),Amt(x.Capital),Amt(x.Npv10),Amt(x.Npv50),Amt(x.Loss),x.AnnualKg.ToString("N3",Model.Culture),Amt(x.AnnualElectric),Amt(x.AnnualWater));
                            grid.Rows[rowIndex].Tag=x;
                            if(!x.Feasible)grid.Rows[rowIndex].Cells[0].Style.ForeColor=Color.FromArgb(149,68,23);
                        }
                        int valid=rows.Count(x=>x.Feasible);
                        info.Text=rows.Count==0?"Üretime uygun raf yeri bulunamadı. Sera ölçülerini kontrol edin.":
                            !rows.Any(x=>x.HasOutput)?"Hiçbir tasarımda medyan ürün oluşmadı. Sezon süresini ve yetiştirme koşullarını kontrol edin.":
                            valid==0?"Hiçbir tasarım asgari medyan ürün hedefine ulaşmadı.":
                            rows.Count(x=>x.Pareto)+" Pareto seçeneği · "+valid+" uygun tasarım · "+count+" ortak risk koşusu";
                        if(valid>0&&rows.Where(x=>x.Feasible).All(x=>x.Loss>=100))info.Text+=" Tüm uygun tasarımlarda her koşunun net bugünkü değeri sıfır veya altında.";
                        if(count<50)info.Text+=" Az örnekle yapılan bu arama ön değerlendirme içindir.";
                    }else{
                        var r=await Task.Run(()=>FinanceRisk.Calculate(snapshot,count,k,token,((IProgress<int>)progress).Report),token);if(d.IsDisposed)return;
                        Action<string,double[]> row=(label,v)=>{grid.Rows.Add(label,v==null?"—":Amt(v[0]),v==null?"—":Amt(v[1]),v==null?"—":Amt(v[2]));};
                        row("Özkaynak NPV (TL)",r.Npv);row("IRR (%) · "+r.IrrCount+" tanımlı örnek",r.Irr);row("Geri ödeme (yıl) · "+r.PaybackCount+" ulaşılan örnek",r.Payback);
                        row("İşletme başa başı (TL/eşd. kg)",r.BreakEven);row("İlk yıl net nakit (TL)",r.AnnualCash);row("Yıllık ürün (kg)",r.YearKg);row("İlk yıl elektrik (kWh)",r.AnnualElectric);row("İlk yıl su (L)",r.AnnualWater);
                        latestFinanceRisk=r;financeSeed=k;for(int m=0;m<r.Monthly.Length;m++)row(snapshot.Harvest.Start().AddMonths(m).ToString("dd.MM.yyyy")+" · net TL",r.Monthly[m]);
                        info.Text="Pozitif NPV olasılığı %"+Amt(r.Probability)+" · dönem içinde geri ödeme %"+Amt(r.PaybackProbability)+" · "+count+" ortak iklim, hasat ve pazar örneği";
                        if(count<50)info.Text+=" · Az örnek: risk yüzdelikleri yalnız ön taramadır.";
                    }}catch(OperationCanceledException){if(!d.IsDisposed)info.Text="Durduruldu.";}catch(Exception ex){if(!d.IsDisposed)info.Text=ex.GetBaseException().Message;}
                    finally{active=null;cts.Dispose();if(!d.IsDisposed){run.Enabled=sizes.Enabled=n.Enabled=seed.Enabled=true;stop.Enabled=false;if(design)refreshAction();}}
                };
                apply.Click+=(o,e)=>{var selected=selection();if(active!=null||selected==null||!selected.Feasible)return;s=selected.Scenario.Snapshot();d.DialogResult=DialogResult.OK;};
                stop.Click+=(o,e)=>{if(active!=null)active.Cancel();};d.FormClosing+=(o,e)=>{if(active!=null)active.Cancel();};if(d.ShowDialog(this)==DialogResult.OK)BindAll();
            }
        }
        void ShowTornado(StudioCase other){
            using(var d=HarvestDialog("Senaryo kıyası · kararı değiştiren girdiler")){
                d.Size=new Size(920,590);var t=Style.Table(1,3);Style.Row(t,60);Style.Row(t,-1);Style.Row(t,45);d.Controls.Add(t);
                var label=Style.Label("Hesaplanıyor…",14,true);t.Controls.Add(label,0,0);var g=Grid("Değişken","A","B","NPV etkisi (TL)","Etki yönü");g.Columns[4].FillWeight=170;t.Controls.Add(g,0,1);
                t.Controls.Add(Style.Label("Her satırda yalnız o girdi A’dan B’ye geçirilir. Ortak etkiler nedeniyle satırların toplamı iki tasarım arasındaki farktan sapabilir.",13),0,2);
                var cts=new CancellationTokenSource();var token=cts.Token;var a=s.Snapshot();double max=0;var effects=new List<ScenarioEffect>();
                g.CellPainting+=(o,e)=>{if(e.RowIndex<0||e.ColumnIndex!=4||e.RowIndex>=effects.Count)return;e.PaintBackground(e.CellBounds,true);var b=e.CellBounds;int mid=b.Left+b.Width/2;
                    e.Graphics.DrawLine(Pens.Gray,mid,b.Top+3,mid,b.Bottom-3);double v=effects[e.RowIndex].Impact;if(!double.IsNaN(v)&&max>0){int w=(int)((b.Width/2-5)*Math.Abs(v)/max);using(var brush=new SolidBrush(v<0?Color.Sienna:Style.Green))e.Graphics.FillRectangle(brush,v<0?mid-w:mid,b.Top+6,w,Math.Max(2,b.Height-12));}e.Handled=true;};
                bool busy=true;d.Shown+=async(o,e)=>{try{var model=await Task.Run(()=>DecisionComparison.Compare(a,other,token),token);if(d.IsDisposed)return;effects=model.Changes;
                    max=effects.Where(x=>!double.IsNaN(x.Impact)).Select(x=>Math.Abs(x.Impact)).DefaultIfEmpty(0).Max();
                    foreach(var x in effects)g.Rows.Add(x.Title,x.Before,x.After,Amt(x.Impact),"");label.Text="Özkaynak NPV (TL)   A "+Amt(model.A.Npv)+"   ·   B "+Amt(model.B.Npv)+"   ·   B − A "+Amt(model.B.Npv-model.A.Npv);
                }catch(OperationCanceledException){}catch(Exception ex){if(!d.IsDisposed)label.Text=ex.GetBaseException().Message;}finally{busy=false;cts.Dispose();}};
                d.FormClosing+=(o,e)=>{if(busy)cts.Cancel();};d.ShowDialog(this);
            }
        }
    }
}
