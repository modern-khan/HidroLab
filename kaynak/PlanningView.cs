using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        ElectricityCalendar electricity;
        readonly Label dailyPower=Style.Label("",14,true),seasonPower=Style.Label("",14,true),annualPower=Style.Label("",14,true);
        Control ElectricityStrip(){
            var line=Style.Table(5,1);line.BackColor=Color.FromArgb(228,238,242);line.Margin=new Padding(3,2,3,1);line.Padding=new Padding(7,0,2,0);
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,66));
            Style.Column(line,34);Style.Column(line,33);Style.Column(line,33);line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,82));
            line.Controls.Add(Style.Label("Elektrik",13,true),0,0);
            var labels=new[]{dailyPower,seasonPower,annualPower};var names=new[]{"Açık gün başına ortalama elektrik","Sezonluk elektrik","Yıllık elektrik"};
            for(int i=0;i<labels.Length;i++){labels[i].AccessibleName=names[i];line.Controls.Add(labels[i],i+1,0);}
            var details=Small("Döküm",74,ShowElectricity);details.AccessibleName="Elektrik tüketim dökümü";details.Dock=DockStyle.Fill;line.Controls.Add(details,4,0);
            return line;
        }
        void UpdateElectricity(){
            if(electricity==null||!electricity.Matches(s.Harvest))electricity=ElectricityCalendar.Calculate(s,layout);
            dailyPower.Text="Gün ort.  "+Kwh(electricity.AverageOperatingDay.Value);
            seasonPower.Text="Sezon  "+Kwh(electricity.Season.Total.Value);
            annualPower.Text="Yıl  "+Kwh(electricity.Year.Total.Value);
        }
        static void AddElectricComparison(DataGridView grid,string name,KilowattHour a,KilowattHour b){
            grid.Rows.Add(name,Kwh(a.Value),Kwh(b.Value),Model.F(b.Value-a.Value)+" kWh");
        }
        void ShowElectricity(){
            using(var dialog=HarvestDialog("Elektrik tüketim dökümü")){
                var table=Style.Table(1,3);Style.Row(table,49);Style.Row(table,39);Style.Row(table,-1);
                string note=electricity.OperatingDays+" açık gün · "+electricity.Start.ToString("dd.MM.yyyy")+" – "+electricity.YearEnd.ToString("dd.MM.yyyy")
                    +". Günlük ortalama, toplam tüketimin açık gün sayısına bölümüdür. Yalnız sezon seçilirse sezon dışındaki cihazlar ve iklimlendirme kapalıdır.";
                table.Controls.Add(Style.Label(note,13),0,0);
                var choice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=200,AccessibleName="Elektrik dönemi"};
                choice.Items.AddRange(new object[]{"Dönem toplamları","Aylık tüketim","Günlük tüketim"});
                var bar=Bar();bar.Controls.Add(choice);table.Controls.Add(bar,0,1);
                var grid=Grid("Dönem","Isıtma (kWh)","Soğutma (kWh)","Cihazlar (kWh)","Toplam (kWh)");
                Action<string,ElectricityUse> add=(label,use)=>grid.Rows.Add(label,Model.F(use.Heating.Value),Model.F(use.Cooling.Value),Model.F(use.Devices.Value),Model.F(use.Total.Value));
                choice.SelectedIndexChanged+=(o,e)=>{
                    grid.Rows.Clear();
                    if(choice.SelectedIndex==0){add("Sezon",electricity.Season);add("Yıl",electricity.Year);}
                    else if(choice.SelectedIndex==1)foreach(var monthGroup in electricity.Days.GroupBy(d=>new DateTime(d.Date.Year,d.Date.Month,1))){
                        add(monthGroup.Key.ToString("MMMM yyyy",Model.Culture),monthGroup.Aggregate(new ElectricityUse(),(total,d)=>total+d.Use));
                    }else foreach(var day in electricity.Days)add(day.Date.ToString("dd.MM.yyyy")+(day.Operating?"":" · kapalı"),day.Use);
                    grid.ClearSelection();
                };
                choice.SelectedIndex=0;table.Controls.Add(grid,0,2);dialog.Controls.Add(table);dialog.ShowDialog(this);
            }
        }
        void ShowCatalog(){
            using(var dialog=HarvestDialog("Veri kataloğu · "+Catalog.Data.dataVersion)){
                dialog.Size=new Size(1000,640);
                var body=Style.Table(1,3);Style.Row(body,35);Style.Row(body,34);Style.Row(body,-1);
                var search=new TextBox{Dock=DockStyle.Fill,AccessibleName="Parametre veya kaynak ara"};
                body.Controls.Add(Style.Label("Parametre veya kaynak ara. Değerin dayanağını ve ilgili yayınları görmek için satıra çift tıklayın.",13),0,0);body.Controls.Add(search,0,1);
                var grid=Grid("Parametre","Değer","Birim","Aralık","Kaynak","Yıl","Belirsizlik");
                grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
                grid.Columns[0].FillWeight=155;grid.Columns[4].FillWeight=175;grid.Columns[5].FillWeight=52;
                Action fill=()=>{
                    grid.Rows.Clear();foreach(var item in Catalog.Data.parameters){
                        var p=item.Value;var src=Catalog.Data.sources[p.source];string name=p.name==null?item.Key:p.name+" · "+item.Key;
                        if((name+" "+src.title).IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)<0)continue;
                        string range=(p.range[0].HasValue?Model.F(p.range[0].Value):"−∞")+" … "+(p.range[1].HasValue?Model.F(p.range[1].Value):"+∞");
                        int ix=grid.Rows.Add(name,string.Join(" / ",p.Numbers().Select(Model.F)),p.unit,range,src.title,p.year.HasValue?p.year.ToString():"Belirtilmedi",
                            p.uncertainty==null?"Bilinmiyor":Model.F(p.uncertainty.amount)+(p.uncertainty.kind=="absolute"?" "+p.unit:" %"));
                        grid.Rows[ix].Tag=item.Key;
                    }
                };
                search.TextChanged+=(o,e)=>fill();grid.CellDoubleClick+=(o,e)=>{
                    if(e.RowIndex<0)return;string id=(string)grid.Rows[e.RowIndex].Tag;var p=Catalog.Data.parameters[id];
                    using(var detail=HarvestDialog(id)){
                        var box=new RichTextBox{ReadOnly=true,DetectUrls=true,Dock=DockStyle.Fill,BackColor=Color.White,Font=Style.Font(15),BorderStyle=BorderStyle.None};
                        var sources=new[]{p.source}.Concat(p.references??new string[0]).Distinct().Select(key=>Catalog.Data.sources[key]);
                        box.Text=id+"\n"+string.Join(" / ",p.Numbers().Select(Model.F))+" "+p.unit+"\n\n"
                            +string.Join("\n\n",sources.Select(src=>src.title+(src.year.HasValue?" · "+src.year:"")+(string.IsNullOrEmpty(src.url)?"":"\n"+src.url)));
                        box.LinkClicked+=(sender,link)=>OpenLink(link.LinkText);detail.Controls.Add(box);detail.ShowDialog(dialog);
                    }
                };
                body.Controls.Add(grid,0,2);dialog.Controls.Add(body);fill();dialog.ShowDialog(this);
            }
        }
        void ShowModelCard(){
            using(var dialog=HarvestDialog("Model kartı")){
                var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Model-karti.txt");
                var body=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,Font=Style.Font(14)};
                try{
                    var text=File.ReadAllText(path);int split=text.IndexOf("2. Saha doğrulaması (",StringComparison.Ordinal);
                    if(split>=0){
                        var pages=new TabControl();body.Text=text.Substring(0,split).TrimEnd();Page(pages,"Matematiksel tutarlılık",body);
                        var field=new RichTextBox{ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.None,Font=Style.Font(14),Text=text.Substring(split)};
                        string fieldTitle=text.Substring(split).Split('\n')[0].Trim().Substring(3);Page(pages,fieldTitle,field);pages.Dock=DockStyle.Fill;dialog.Controls.Add(pages);
                    }else{body.Text=text;dialog.Controls.Add(body);}
                }catch(IOException){body.Text="Bu dağıtımın test kartı bulunamadı.";dialog.Controls.Add(body);}
                dialog.ShowDialog(this);
            }
        }
    }
}
