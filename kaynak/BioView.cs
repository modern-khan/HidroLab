using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        readonly TabPage bioPage=new TabPage("Biyofizik");
        readonly DataGridView bioGrid=Grid("Büyüklük","Takvim günü");
        readonly Label bioDate=Style.Label("",17,true);
        readonly BioChart bioChart=new BioChart();
        readonly ComboBox bioSignal=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=172};
        ClimateRisk latestRisk;
        bool ExperimentalModel(){
            return s.ModelRevision==8&&(s.Bio["zones"]>1||!s.Mushroom&&(s.Bio["dynamicCarbon"]==1||s.Bio["reservoirEnabled"]==1));
        }
        string ExperimentalDetails(){
            var parts=new System.Collections.Generic.List<string>();
            if(s.Bio["zones"]>1)parts.Add("Raf bölgesi sayısı "+Math.Max(1,Math.Min((int)s.Bio["zones"],layout.Tiers)));
            if(!s.Mushroom&&s.Bio["dynamicCarbon"]==1)parts.Add("Dinamik karbon açık");
            if(!s.Mushroom&&s.Bio["reservoirEnabled"]==1)parts.Add("Tank "+Model.F(s.Bio["reservoirLitres"])+" L · en az bir elementin alt sınırın altına düştüğü gün sayısı "+energy.BioYear.Days.Count(x=>x.Operating&&x.NutrientShortfall));
            return string.Join(" · ",parts)+". Bağımsız saha doğrulaması yok.";
        }
        void AppendBioReport(StringBuilder report){
            report.Append("<h2>Hesap modeli ").Append(s.ModelRevision).Append("</h2>");
            if(s.ModelRevision!=8)return;
            report.Append("<p>Verim yöntemi · ").Append(s.YieldMethodName(s.LightYield)).Append("</p>");
            if(ExperimentalModel())report.Append("<p class='note'><strong>Deneysel model</strong> · ").Append(ExperimentalDetails()).Append("</p>");
            if(!production.YieldMissing){
                var period=production.Year;
                report.Append("<p>Yıllık tur sayısı · ").Append(period.ScheduledTours).Append(" planlı, ").Append(period.BiologicalTours)
                    .Append(" biyolojik, ").Append(period.Events.Count).Append(" satılabilir. Hasat kayıplarından sonra gram hassasiyetinde sıfır görünen turlar satış hesabına girmez.</p>");
            }
            AppendFinanceReport(report);
            report.Append("<p>").Append(System.Net.WebUtility.HtmlEncode(BioNotes()).Replace("\n","<br>")).Append("</p>");
            if(latestRisk==null){report.Append("<p>Bu senaryo için gözleme dayalı iklim dağılımı henüz hesaplanmadı.</p>");return;}
            report.Append("<h2>İklim riski</h2><p>").Append(System.Net.WebUtility.HtmlEncode(latestRisk.Station)).Append(" · ").Append(latestRisk.Years)
                .Append(" sentetik yıl · tohum ").Append(latestRisk.Seed).Append(" · 7 günlük bloklar · aynı günün NOAA havası ve NASA POWER ışınımı</p><table><tr><th>Ölçüt</th><th>P10</th><th>Medyan</th><th>P90</th></tr>");
            Action<string,double[]> row=(title,v)=>{report.Append("<tr><td>").Append(title).Append("</td>");foreach(var n in v)report.Append("<td>").Append(Model.F(n)).Append("</td>");report.Append("</tr>");};
            row("Sezon elektriği (kWh)",latestRisk.SeasonElectric);row("Yıl elektriği (kWh)",latestRisk.Electric);
            if(latestRisk.YieldKnown){row("Sezon taze ürün orta değeri (kg)",latestRisk.SeasonYield);row("Yıl taze ürün orta değeri (kg)",latestRisk.YearYield);row("Yıllık hasat turu",latestRisk.Tours);}
            if(latestRisk.Threshold!=null)row("İlk hasat eşiği (°C·gün)",latestRisk.Threshold);
            if(latestRisk.FirstDays!=null)row("İlk hasat günü (hasat görülen "+latestRisk.YearsWithHarvest+" örnek)",latestRisk.FirstDays);
            report.Append("</table>");
        }
        void BuildBiophysics(){
            var root=Style.Table(1,4);Style.Row(root,38);Style.Row(root,37);Style.Row(root,35);Style.Row(root,-1);bioPage.Controls.Add(root);
            var bar=Bar();bar.Controls.Add(Small("Model ayarları",125,ShowBioSettings));bar.Controls.Add(Small("Günlük kayıtlar",126,ShowBioDays));
            bar.Controls.Add(Small("İklim riski",112,ShowWeatherRisk));bar.Controls.Add(Small("Sürüm kıyası",120,ShowVersionAudit));bar.Controls.Add(Small("Katsayılar",110,ShowBioSources));
            root.Controls.Add(bar,0,0);var extra=Bar();extra.Controls.Add(Small("Hasat eşiğini kalibre et",182,ShowHarvestCalibration));extra.Controls.Add(Small("Verim yöntemlerini karşılaştır",216,ShowLightYield));root.Controls.Add(extra,0,1);root.Controls.Add(bioDate,0,2);
            var split=GridTable(51,49);root.Controls.Add(split,0,3);split.Controls.Add(bioGrid,0,0);
            var right=Style.Table(1,2);Style.Row(right,35);Style.Row(right,-1);right.Padding=new Padding(12,0,0,0);split.Controls.Add(right,1,0);
            bioSignal.Items.AddRange(new object[]{"Bağıl nem (%)","CO₂ (ppm)","İç sıcaklık (°C)","VPD (kPa)"});bioSignal.SelectedIndex=0;bioSignal.AccessibleName="Saatlik değişken";
            bioSignal.SelectedIndexChanged+=(o,e)=>RefreshBioChart();right.Controls.Add(bioSignal,0,0);right.Controls.Add(bioChart,0,1);bioChart.Dock=DockStyle.Fill;
        }
        void RefreshBioChart(){
            double[] v=null;
            if(energy!=null&&energy.BioYear!=null&&energy.BioYear.Selected.Operating){
                v=bioSignal.SelectedIndex==0?energy.Humidity:bioSignal.SelectedIndex==1?energy.Carbon:bioSignal.SelectedIndex==2?energy.Indoor:
                    energy.Indoor.Select((t,i)=>BioPhysics.Vpd(t,BioPhysics.Vapor(t,energy.Humidity[i]))).ToArray();
            }
            double? targetLine=bioSignal.SelectedIndex==0?(double?)(s.Mushroom?s.Fungus.Values["humidity"]:s.Plant.Values["humidity"]):bioSignal.SelectedIndex==2?(double?)s.Target():null;
            bioChart.Set(v,bioSignal.Text,targetLine);
        }
        void RefreshBio(){
            bioGrid.Rows.Clear();RefreshBioChart();if(energy==null)return;
            if(energy.BioYear==null){bioDate.Text="Bu dosyada model 7 seçili. Model ayarlarından B sürümüne geçebilirsiniz.";return;}
            var d=energy.BioYear.Selected;bioDate.Text=d.Date.ToString("d MMMM yyyy",Model.Culture)+"   ·   "+d.Stage;
            if(!d.Operating){bioGrid.Rows.Add("İşletme takvimi","Seçilen ayda kapalı");return;}
            Action<string,string> row=(k,v)=>bioGrid.Rows.Add(k,v);
            row("Kanıt düzeyi",EvidenceLabel(s));
            row("Verim yöntemi",s.YieldMethodName(s.LightYield));
            if(ExperimentalModel())row("Deneysel model",ExperimentalDetails());
            if(d.NutrientShortfall)row("Tank uyarısı","Bugün en az bir element türün alt sınırının altında kaldı. Dozlama hızını ve tank derişimlerini inceleyin.");
            row("Ortalama iç hava",Model.F(d.MeanT)+" °C   ·   %"+Model.F(d.Rh)+" BN");
            row("VPD ve CO₂",Model.F(d.Vpd)+" kPa   ·   "+Model.F(d.Co2)+" ppm");
            if(d.ZoneTemperature!=null&&d.ZoneTemperature.Length>1)for(int z=0;z<d.ZoneTemperature.Length;z++)row("Raf bölgesi "+(z+1),Model.F(d.ZoneTemperature[z])+" °C · %"+Model.F(d.ZoneHumidity[z])+" BN · "+Model.F(d.ZoneCo2[z])+" ppm");
            if(!s.Mushroom&&s.Bio["dynamicCarbon"]==1)row("Net karbon / verilen CO₂",Model.F(d.NetCarbonMol)+" mol / "+Model.F(d.Co2InjectedG)+" g");
            if(d.NutrientMgL!=null){row("Tank hacmi / su girdisi",Model.F(d.ReservoirVolumeL)+" / "+Model.F(d.ReservoirWaterL)+" L");row("Tank tahliyesi / element dozu",Model.F(d.ReservoirPurgeL)+" L / "+Model.F(d.NutrientAddedG)+" g");for(int j=0;j<Model.Minerals.Length;j++)row(Model.Minerals[j]+" · tank / alınan / doz",Model.F(d.NutrientMgL[j])+" mg/L · "+Model.F(d.NutrientUptakeByElementG[j])+" / "+Model.F(d.NutrientAddedByElementG[j])+" g");}
            row("Sisleme / nem alma",Model.F(d.Misted)+" / "+Model.F(d.Drained)+" L");
            row("Yüzey buharlaşması / yoğuşma",Model.F(d.Evaporated)+" / "+Model.F(d.Condensed)+" L");
            if(!s.Mushroom){row("Terleme",Model.F(d.Transpired)+" L");row("Yaprak alanı / yaprak direnci",Model.F(d.Lai)+" m²/m²   ·   "+Model.F(d.LeafResistance)+" s/m");
                row("Bugünkü / evredeki ısı toplamı",Model.F(d.Gdd)+" / "+Model.F(d.Progress)+" °C·gün");}
            else{row("Kalan kuru substrat / su",Model.F(d.DryKg)+" / "+Model.F(d.WaterKg)+" kg");row("Substrat nemi (yaş baz)","%"+Model.F(d.Moisture));
                row("Solunumda tüketilen kuru madde",Model.F(d.SubRespired*1000)+" g");}
            row("Modelin günlük büyüme tepkisi",production.SuitabilityMissing?"Işık ölçümü gerekli":"%"+Model.F(100*d.Response));
        }
        void ShowBioSettings(){
            using(var d=HarvestDialog("Biyofizik model ayarları")){
                var root=Style.Table(1,2);Style.Row(root,-1);Style.Row(root,44);d.Controls.Add(root);
                var host=new Panel{Dock=DockStyle.Fill};root.Controls.Add(host,0,0);var pane=new InputPane(host);
                int revision=s.ModelRevision;var settings=new System.Collections.Generic.Dictionary<string,double>(s.Bio);
                pane.Choice("Hesap modeli",new[]{Pair("8","8 · Birleşik sera modeli"),Pair("7","7 · Önceki model")},revision.ToString(),x=>revision=int.Parse(x));
                pane.Group("Hava ve su");foreach(var i in Catalog.Inputs("bioInput")){
                    if(i.Key=="zones")pane.Group("Deneysel raf bölgeleri · saha doğrulaması yok");
                    if(i.Key=="dynamicCarbon"&&!s.Mushroom)pane.Group("Deneysel karbon ve fotosentez");
                    if(i.Key=="reservoirEnabled"&&!s.Mushroom)pane.Group("Deneysel element bilançosu");
                    if(i.Key=="dynamicCarbon"||i.Key=="reservoirEnabled"){
                        if(!s.Mushroom)pane.Choice(i.Name,new[]{Pair("0","Kapalı · önceki yöntem"),Pair("1","Açık · deneysel")},settings[i.Key]==1?"1":"0",x=>settings[i.Key]=x=="1"?1:0);
                        continue;
                    }
                    if(i.Key=="measuredFae"){
                        if(s.Mushroom)pane.Choice("Taze hava hesabı",new[]{Pair("0","Fan programı ve sızıntı"),Pair("1","Ölçülen toplam hava değişimi")},settings[i.Key]==1?"1":"0",x=>settings[i.Key]=x=="1"?1:0);
                        continue;
                    }
                    if(s.Mushroom&&(i.Key.StartsWith("photo")||i.Key.StartsWith("co2")||i.Key.StartsWith("reservoir")||i.Key.StartsWith("nutrient")||i.Key=="dynamicCarbon"))continue;
                    if(s.Mushroom&&(i.Key=="laiScale"||i.Key=="rsScale")||!s.Mushroom&&(i.Key=="rewater"||i.Key=="blockWater"))continue;
                    pane.Number(i,settings[i.Key],x=>settings[i.Key]=x);
                }
                bool tuned=false;ThermalOverride tune=null,previous=null;
                if(!s.Mushroom){
                    pane.Group("Türe özel ısı toplamı");var p=BioCatalog.Data.Plants[s.Plant.Plant];
                    var source=s.ThermalSettings();tune=new ThermalOverride{Base=source.Base,First=source.First,Samples=source.Samples,Provenance=source.Provenance,FirstDate=source.FirstDate,LastDate=source.LastDate};
                    tuned=s.ThermalOverrides.TryGetValue(s.Plant.Plant,out previous);
                    var use=new CheckBox{Text="Yerel eşikleri kullan",Checked=tuned,AutoSize=true,AccessibleName="Yerel ısıl eşikler"};pane.Wide(use,32);
                    var lower=pane.Number(Catalog.InputFor("bioTune","base"),tune.Base,x=>tune.Base=x);
                    var upper=pane.Number(Catalog.InputFor("bioTune","first"),tune.First,x=>tune.First=x);
                    lower.Maximum=(decimal)Math.Min((double)lower.Maximum,p.Cap-.1);
                    lower.Enabled=upper.Enabled=tuned;use.CheckedChanged+=(o,e)=>{tuned=use.Checked;lower.Enabled=upper.Enabled=tuned;};
                }
                var ok=Small("Ayarları uygula",150);ok.DialogResult=DialogResult.OK;var cancel=Small("Vazgeç",100);cancel.DialogResult=DialogResult.Cancel;
                var bar=Bar();bar.Controls.Add(ok);bar.Controls.Add(cancel);root.Controls.Add(bar,0,1);d.AcceptButton=ok;d.CancelButton=cancel;
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                s.ModelRevision=revision;s.Bio=settings;
                if(!s.Mushroom){if(tuned){if(previous!=null&&(previous.Base!=tune.Base||previous.First!=tune.First)){tune.Samples=null;tune.Provenance=tune.FirstDate=tune.LastDate=null;}s.ThermalOverrides[s.Plant.Plant]=tune;}else s.ThermalOverrides.Remove(s.Plant.Plant);}BindAll();
            }
        }
        string BioNotes(){
            var b=new StringBuilder();b.AppendLine("Kanıt düzeyi · "+EvidenceLabel(s));
            if(!s.Mushroom){
                var p=BioCatalog.Data.Plants[s.Plant.Plant];var tune=s.ThermalSettings();if(!string.IsNullOrEmpty(tune.Provenance))b.AppendLine(tune.Provenance);var hp=HarvestCatalog.Data.Profiles[s.Plant.Plant].Values;
                double first=s.ThermalOverrides.ContainsKey(s.Plant.Plant)?tune.First:tune.First*s.Harvest.For(s.Plant.Plant).FirstDays/hp.FirstDays;
                b.AppendLine(Model.Data.plants[s.Plant.Plant].name+" · "+p.Note);
                b.AppendLine("Etkin taban "+Model.F(tune.Base)+" °C · üst sınır "+Model.F(p.Cap)+" °C · ilk hasat "+Model.F(first)+" °C·gün"+(s.ThermalOverrides.ContainsKey(s.Plant.Plant)?" · yerel giriş":""));
                b.AppendLine("Terleme modelinde evreye göre yaprak alanı, yaprak direnci ve yaprağa ulaşan ışınım kullanılır.");
                b.AppendLine(s.Plant.Plant=="lettuce"?"Marulda yaprak alanı ve molar iletkenlik deneye dayanır. Evre çarpanları ve 25 °C hacim dönüşümü varsayımdır.":s.Plant.Plant=="tomato"?"Domates LAI değerleri sera deneyinden alınmıştır. Yaprak direnci grup varsayımıdır.":"LAI ve yaprak direnci ürün grubu için planlama varsayımıdır.");
                b.AppendLine(p.LightSource=="b.herbs"?"Işık tepkisinde çeşit deneyinden aktarılan noktalar kullanılır. Deney sınırları dışındaki davranış varsayımdır.":"Işık doyumu ve ölçütlerin göreli etkisi kalibre edilmemiş planlama eğrileridir.");
                b.AppendLine("Besin, kök bölgesi ve pH için katalog aralıkları çevresinde ikinci dereceden tepki, ışık için doyum kullanılır. Sınırlayıcı etken ve zaman içindeki maruziyet ürün kütlesini etkiler.");
                if(p.EcNodes!=null)b.AppendLine("Besin çözeltisi EC deneyi "+Model.F(p.EcNodes[0])+" → "+Model.F(p.EcNodes[1])+" dS/m · bağıl taze verim 1 → "+Model.F(p.EcRatio)+". Deney dışı eğri varsayımdır.");
                b.AppendLine("Ölçütlerin tepki üsleri (planlama) · "+string.Join(", ",p.Impact.Select(x=>x.Key+" "+Model.F(x.Value)))+". Işık doyum üssü "+Model.F(p.LightShape)+".");
                foreach(var id in new[]{p.Source,p.LightSource,p.EcSource,"b.pm",s.Plant.Plant=="lettuce"?"b.romaine":s.Plant.Plant=="tomato"?"b.tomatolai":"b.wur"}.Distinct())AppendSource(b,id);
            }else{
                var pair=BioCatalog.Pair(s);var key=s.Fungus.Species;var room=BioCatalog.Room(s.Fungus);
                b.AppendLine(Mycology.Profiles[key].Name+" · "+Mycology.Substrates[s.Fungus.Substrate]);
                b.AppendLine(FungusYieldBasis(s));if(pair!=null)b.AppendLine(pair.Note);
                b.AppendLine(room.Note+" Tek ayar olarak bildirilen ışık, nem, sıcaklık veya CO₂ değeri koşul sayımına katılmaz. Uyum puanı, karşılaştırılabilen ölçütlerin aralıkta kalan payıdır.");
                b.AppendLine("Parti bazında başlangıç kuru kg, kalan su, solunumda tüketilen karbonhidrat ve her flaşta çıkan ürün izlenir. Girilen parti BE değeri veya kullanıcı verim aralığı önceliklidir.");
                double incub;var v=BioCatalog.Values(s);var local=s.Harvest.For(s);
                if(pair==null||!pair.NoGrowth||BioCatalog.HasLocalYield(s)){
                    b.AppendLine("Seçili evreden ilk flaşa "+Model.F(BioCatalog.FirstFungus(s,out incub))+" referans gün · plan "+v.Picks+" tur. Hazır bloklarda ön üretim tesis dışındadır.");
                    if(local.CustomFirst||pair==null||!pair.First.HasValue)b.AppendLine("İlk hasat süresi kullanıcı veya planlama değeridir.");
                    if(s.Fungus.Stage=="incubation"&&pair!=null&&pair.Clock!=null)b.AppendLine("Odaya alınmadan önceki kolonizasyon deneyde zamanlanmadı. Aşılamadan başlayan planda tür takviminin %60'ı bu süreye eklenir.");
                    if(s.Fungus.Stage!="incubation"&&pair!=null&&pair.Clock==null&&!pair.Incubation.HasValue)b.AppendLine("Hazır bloğun kalan süresi, tam referans süresinden tahmin edilen %60 misel dönemi çıkarılarak hesaplanır.");
                    int cycle=BioCatalog.MinimumCycle(s);if(cycle>0)b.AppendLine("Bir partinin asgari oda kullanım süresi "+cycle+" gün. Yeni parti son flaş, çevrim süresi ve temizlik sonrasında başlar.");
                    if(v.Picks>1)b.AppendLine(pair!=null&&pair.Interval.HasValue&&!local.CustomInterval&&v.Interval==pair.Interval?"İki flaş başlangıcı arasındaki deney aralığı "+v.Interval+" gündür.":"Tur aralığı planlama veya kullanıcı değeridir.");
                    if(v.Picks>1)b.AppendLine(pair!=null&&pair.Shares!=null&&pair.Shares.Length==v.Picks?"Flaş payları tartılmış hasatlardan gelir.":"Flaşlar arasındaki kütle dağılımı planlama varsayımıdır.");
                }
                if(pair!=null&&pair.Picks.HasValue&&v.Picks!=pair.Picks.Value)b.AppendLine("Kaynağın kapsadığı "+pair.Picks.Value+" flaşın toplam BE bütçesi, seçilen "+v.Picks+" tura dağıtılmıştır.");
                if(pair!=null&&pair.FruitDry.HasValue)b.AppendLine("Taze mantarda kuru madde %"+Model.F(100*pair.FruitDry.Value)+" · ayrı reçeteden aktarılan ölçüm.");
                b.AppendLine(pair!=null&&pair.IncCO2Wet.HasValue?"Misel evresinde CO₂ ve ısı katsayıları yaş talaş kütlesine göre deneyden gelir. Diğer evrelerde türün planlama katsayıları kullanılır.":"Bu eşleşmede solunum ve ısı için türün planlama katsayıları kullanılır.");
                foreach(string id in new[]{room.Source,pair==null?null:pair.Source,pair==null?null:pair.DrySource,pair!=null&&pair.IncCO2Wet.HasValue?"b.resp":null}.Where(id=>id!=null).Distinct())AppendSource(b,id);
            }
            if(!s.Mushroom&&s.Bio["dynamicCarbon"]==1)
                b.AppendLine("Net karbon, gece solunumu dahil hasat dönemi boyunca birikir. Mol başına 30 g karbonhidrat eşdeğeri, yenilebilir pay ve kuru madde oranı taze ürün sınırını belirler.");
            else if(!s.Mushroom&&(s.LightYield||s.Bio["reservoirEnabled"]==1)){
                if(!s.LightYield)b.AppendLine("Işık kullanım katsayıları tankın element alımı tahmininde kullanılır.");
                b.AppendLine(s.Plant.Plant=="lettuce"?"LUE · ölçülmüş (marul, erken/geç), yenilebilir pay ve kuru madde planlama varsayımı.":"LUE · grup profili (marul deneyinden aktarım), yenilebilir pay ve kuru madde planlama varsayımı.");AppendSource(b,"c.lue");
            }
            return b.ToString();
        }
        static void AppendSource(StringBuilder b,string id){var z=Catalog.Data.sources[id];b.AppendLine().AppendLine(z.title);if(!string.IsNullOrEmpty(z.url))b.AppendLine(z.url);}
        public static string EvidenceLabel(StudioCase scenario){
            if(!scenario.Mushroom)return BioCatalog.Data.Plants[scenario.Plant.Plant].Evidence+" · ilk hasat eşiği ve gelişim profili";
            if(scenario.ModelRevision==7)return "grup profili · Model 7 tür takvimi";
            var v=scenario.Harvest.For(scenario);
            if(v.MeasuredBE&&!v.RecordedDry.HasValue)return "veri eksik · yerel parti tartımı bekleniyor";
            if(BioCatalog.HasLocalYield(scenario))return v.MeasuredBE?"ölçülmüş · kullanıcı parti kaydı":"planlama varsayımı · kullanıcı verim aralığı";
            var p=BioCatalog.Pair(scenario);
            if(p==null)return "veri eksik · bu reçeteye ait BE yok";
            if(!string.IsNullOrEmpty(p.Transfer))return "grup profili · "+p.Transfer;
            if(p.Recipe==null)return "grup profili · aynı substrat, deney reçetesi tam eşleştirilemiyor";
            if(!p.Matches(scenario.Fungus)||scenario.Fungus.System!="bag")return "grup profili · deneyden farklı reçete veya sistem";
            return p.NoGrowth?"ölçülmüş · deneyde gelişme görülmedi":"ölçülmüş · yayımlanmış substrat deneyi";
        }
        public static string FungusYieldBasis(StudioCase scenario){
            var v=BioCatalog.Values(scenario);
            if(v.MeasuredBE){if(!v.RecordedDry.HasValue)return "Yerel BE için parti tartımını kaydedin.";double dry=v.RecordedDry.Value,fresh=v.RecordedFresh.Value;return "Yerel BE %"+Model.F(100*fresh/dry)+" ("+Model.F(fresh)+" kg taze / "+Model.F(dry)+" kg kuru).";}
            var pair=BioCatalog.Pair(scenario);
            if(!BioCatalog.HasLocalYield(scenario)){
                if(pair==null)return "Bu reçeteye ait BE bulunamadı. Hasat planından yayımlanmış deneyi seçebilir veya kendi tartımınızı girebilirsiniz.";
                if(pair.NoGrowth)return "Bu deney reçetesinde misel ve hasat görülmedi. Yerel parti kaydıyla değiştirilebilir.";
            }
            return Mycology.Substrates[scenario.Fungus.Substrate]+" · BE %"+Model.F(v.Low)+(v.Low==v.High?"":"–"+Model.F(v.High))+" · "+EvidenceLabel(scenario)+".";
        }
        void ShowBioSources(){
            using(var d=HarvestDialog("Katsayıların dayanağı")){
                var t=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,Font=Style.Font(15),Text=BioNotes()};
                t.LinkClicked+=(o,e)=>OpenLink(e.LinkText);d.Controls.Add(t);d.ShowDialog(this);
            }
        }
        void ShowBioDays(){
            if(energy.BioYear==null){ShowBioSettings();return;}
            using(var d=HarvestDialog("Günlük iklim ve üretim kayıtları")){
                var g=Grid("Tarih","Evre","Hava °C","BN %","CO₂ ppm","VPD kPa",s.Mushroom?"Kuru kg":"°C·gün",s.Mushroom?"Su kg":"Terleme L","kWh");
                foreach(var v in energy.BioYear.Days)if(v.Operating)g.Rows.Add(v.Date.ToString("dd.MM.yy"),v.Stage,Model.F(v.MeanT),Model.F(v.Rh),Model.F(v.Co2),Model.F(v.Vpd),Model.F(s.Mushroom?v.DryKg:v.Gdd),Model.F(s.Mushroom?v.WaterKg:v.Transpired),Model.F(v.Use.Total.Value));
                else g.Rows.Add(v.Date.ToString("dd.MM.yy"),v.Stage,"—","—","—","—","—","—","0");
                d.Controls.Add(g);d.ShowDialog(this);
            }
        }
        void ShowWeatherRisk(){
            if(s.ModelRevision!=8){ShowBioSettings();return;}
            using(var d=HarvestDialog("Geçmiş iklimden üretim riski")){
                var root=Style.Table(1,5);Style.Row(root,54);Style.Row(root,43);Style.Row(root,-1);Style.Row(root,58);Style.Row(root,32);d.Controls.Add(root);
                var archive=WeatherHistory.For(s.City);if(archive==null)return;
                root.Controls.Add(Style.Label(archive.Description,15,true),0,0);
                var bar=Bar();var years=new NumericUpDown{Minimum=20,Maximum=500,Increment=10,Value=latestRisk==null?50:latestRisk.Years,Width=65,AccessibleName="Sentetik yıl sayısı"};
                var seed=new NumericUpDown{Minimum=0,Maximum=999999,Value=latestRisk==null?42:latestRisk.Seed,Width=78,AccessibleName="Örnekleme tohumu"};
                var run=Small("Hesapla",105);var stop=Small("Durdur",88);stop.Enabled=false;
                bar.Controls.Add(Style.Label("Yıl sayısı",13));bar.Controls.Add(years);bar.Controls.Add(Style.Label("Tohum",13));bar.Controls.Add(seed);bar.Controls.Add(run);bar.Controls.Add(stop);root.Controls.Add(bar,0,1);
                var grid=Grid("Dönem ve ölçüt","P10","Medyan","P90");grid.Columns[0].FillWeight=170;root.Controls.Add(grid,0,2);
                root.Controls.Add(Style.Label("Sıcaklık, çiy noktası ve uydu kaynaklı ışınım aynı 7 günlük bloktan gelir. P10–P90 simülasyonların orta %80’idir. Taze ürün için her yılın kütle aralığının ortası kullanılır.",13),0,3);
                var statusLabel=Style.Label("",13);root.Controls.Add(statusLabel,0,4);CancellationTokenSource active=null;
                Action<ClimateRisk> show=r=>{grid.Rows.Clear();Action<string,double[]> add=(k,v)=>grid.Rows.Add(k,Model.F(v[0]),Model.F(v[1]),Model.F(v[2]));
                    add("Sezon elektriği (kWh)",r.SeasonElectric);add("Yıl elektriği (kWh)",r.Electric);
                    if(r.YieldKnown){add("Sezon taze ürünü (kg)",r.SeasonYield);add("Yıl taze ürünü (kg)",r.YearYield);add("Yılda hasat turu",r.Tours);}
                    else grid.Rows.Add("Üretim",s.Mushroom?production.MissingLabel:"Işık ölçümü gerekli","—","—");if(r.Threshold!=null)add("İlk hasat eşiği (°C·gün)",r.Threshold);if(r.FirstDays!=null)add("İlk hasat günü (hasatlı "+r.YearsWithHarvest+" yıl)",r.FirstDays);statusLabel.Text=r.Years+" sentetik yıl   ·   tohum "+r.Seed;};
                if(latestRisk!=null)show(latestRisk);
                run.Click+=async(o,e)=>{
                    active=new CancellationTokenSource();var cancel=active;var token=cancel.Token;int n=(int)years.Value,k=(int)seed.Value;
                    run.Enabled=years.Enabled=seed.Enabled=false;stop.Enabled=true;statusLabel.Text="İklim yılları hesaplanıyor…";
                    var snapshot=s.Snapshot();var progress=new Progress<int>(i=>{if(!d.IsDisposed&&active==cancel)statusLabel.Text=i+" / "+n+" yıl";});
                    try{var r=await Task.Run(()=>ClimateRisk.Calculate(snapshot,n,k,token,i=>((IProgress<int>)progress).Report(i)),token);
                        if(!d.IsDisposed&&!token.IsCancellationRequested){latestRisk=r;show(r);}}
                    catch(OperationCanceledException){if(!d.IsDisposed)statusLabel.Text="Hesap durduruldu.";}
                    catch(Exception ex){if(!d.IsDisposed)statusLabel.Text=ex.GetBaseException().Message;}
                    finally{active=null;cancel.Dispose();if(!d.IsDisposed){run.Enabled=years.Enabled=seed.Enabled=true;stop.Enabled=false;}}
                };
                stop.Click+=(o,e)=>{if(active!=null)active.Cancel();};d.FormClosing+=(o,e)=>{if(active!=null)active.Cancel();};d.ShowDialog(this);
            }
        }
        void ShowVersionAudit(){
            using(var d=HarvestDialog("Aynı sera için model 7 ve 8")){
                var list=Grid("Aynı koşullarda","Model 7","Model 8","Fark (8 − 7)","Neden değişti?");list.Columns[4].FillWeight=200;list.Columns[0].FillWeight=155;
                var root=Style.Table(1,3);Style.Row(root,46);Style.Row(root,-1);Style.Row(root,62);d.Controls.Add(root);
                var txt=Style.Label("Sürüm kıyası hesaplanıyor…",14,true);root.Controls.Add(txt,0,0);root.Controls.Add(list,0,1);
                root.Controls.Add(Style.Label("Duyarlılık satırları tek bir girdiyi değiştirir. Bağımsız saha ölçümüyle karşılaştırma ve sensör zaman ayarları İklim ve enerji bölümünde bulunur.",13),0,2);
                var token=new CancellationTokenSource();bool running=true;var snapshot=s.Snapshot();d.FormClosing+=(o,e)=>{if(running)token.Cancel();};
                d.Shown+=async(o,e)=>{try{
                    var lines=await Task.Run(()=>ModelAudit.Compare(snapshot,token.Token));if(d.IsDisposed)return;
                    foreach(var row in lines)list.Rows.Add(row);txt.Text="Aynı yerleşim, üretim takvimi ve aylık dış iklim";
                }catch(OperationCanceledException){}catch(Exception ex){if(!d.IsDisposed)txt.Text=ex.GetBaseException().Message;}finally{running=false;token.Dispose();}};
                d.ShowDialog(this);
            }
        }
    }
    sealed class BioChart:Control {
        double[] values;string unit="";double? target;
        public BioChart(){DoubleBuffered=true;AccessibleName="Gün içi iklim grafiği";BackColor=Color.White;}
        public void Set(double[] data,string label,double? setpoint){values=data;unit=label;target=setpoint;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;int w=Width-64,h=Height-70;if(w<40||h<40)return;
            int x=49,y=23;using(var f=Style.Font(12))using(var line=new Pen(Color.FromArgb(39,109,85),2)){
                if(values==null){g.DrawString("Bu dönemde iklim kaydı yok.",f,Brushes.DimGray,x,y);return;}
                double lo=values.Min(),hi=values.Max();if(target.HasValue){lo=Math.Min(lo,target.Value);hi=Math.Max(hi,target.Value);}
                double pad=Math.Max(.1,(hi-lo)*.08);lo-=pad;hi+=pad;
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                for(int i=0;i<4;i++){int py=y+h*i/3;g.DrawLine(Pens.Gainsboro,x,py,x+w,py);g.DrawString((hi-(hi-lo)*i/3).ToString("0.#",Model.Culture),f,Brushes.DimGray,1,py-7);}
                if(target.HasValue)using(var mark=new Pen(Color.DarkGoldenrod,1)){float py=(float)(y+h*(hi-target.Value)/(hi-lo));mark.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;g.DrawLine(mark,x,py,x+w,py);g.DrawString("Hedef "+Model.F(target.Value),f,Brushes.DarkGoldenrod,x+w-82,py-15);}
                var pts=values.Select((v,i)=>new PointF(x+w*i/96f,(float)(y+h*(hi-v)/(hi-lo)))).ToArray();g.DrawLines(line,pts);
                g.DrawString(unit,f,Brushes.DimGray,x,y-21);
                foreach(int t in new[]{0,6,12,18,24})g.DrawString(t.ToString("00"),f,Brushes.DimGray,x+w*t/24-8,y+h+6);
            }
        }
    }
}
