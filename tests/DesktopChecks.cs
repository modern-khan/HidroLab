using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using HidroLab;

static class DesktopChecks {
    static IEnumerable<Control> Descendants(Control parent){
        foreach(Control child in parent.Controls){
            yield return child;
            foreach(var item in Descendants(child))yield return item;
        }
    }
    public static void Run(Action<string,bool,string> check){
        // Exercise the shipped form in memory. No modal prompts or live desktop input.
        using(var form=new StudioForm()){
            var view=Descendants(form);
            var cards=view.OfType<Button>().Where(x=>x.GetType().Name=="MetricCard").ToList();
            check("Yeni senaryo temiz başlar, dört özet kartı klavye ile erişilebilirdir",
                !form.Text.Contains("Kaydedilmedi")&&cards.Count==4&&cards.All(b=>b.TabStop&&!string.IsNullOrEmpty(b.AccessibleDescription)),"");
            var rows=view.OfType<NumericUpDown>().Single(x=>x.AccessibleName==Catalog.Data.parameters["geometry.rows"].name);
            var original=rows.Value;rows.Value=4;
            check("Raf taşması ve kaydedilmemiş düzenleme görünür",form.Text.Contains("Kaydedilmedi")&&
                view.OfType<Label>().Any(x=>x.Text.Contains("8 raf istendi, 6 raf sığıyor")),"");
            rows.Value=original;
            check("Ayar geri alınınca değişiklik işareti kalkar",!form.Text.Contains("Kaydedilmedi"),"");
            var modes=view.OfType<ComboBox>().Single(x=>x.AccessibleName=="Üretim modu");
            modes.SelectedValue="fungus";
            var values=view.OfType<Label>().Where(x=>x.AccessibleName=="İlk yıl satış geliri"||x.AccessibleName=="İlk yıl faaliyet nakdi").ToArray();
            check("Fiyatı eksik mantarda gelir ve nakit boş kalır, fiyat girişi önerilir",
                form.CurrentCase.Mushroom&&values.Length==2&&values.All(x=>x.Text=="—")&&view.OfType<Button>().Any(x=>x.Text=="Satış fiyatı gir"),"");
        }
    }
}
